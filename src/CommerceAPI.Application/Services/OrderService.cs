using CommerceAPI.Application.Constants;
using CommerceAPI.Application.DTOs.Order;
using CommerceAPI.Application.Exceptions;
using CommerceAPI.Application.Interfaces;
using CommerceAPI.Application.Interfaces.Repositories;
using CommerceAPI.Application.Interfaces.Security;
using CommerceAPI.Application.Interfaces.Services;
using CommerceAPI.Domain.Constants;
using CommerceAPI.Domain.Entities;
using CommerceAPI.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace CommerceAPI.Application.Services;

public class OrderService : IOrderService
{
    private readonly IOrderRepository _orderRepository;
    private readonly ICartRepository _cartRepository;
    private readonly IProductRepository _productRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILogger<OrderService> _logger;
    private readonly ICacheService _cacheService;

    public OrderService(
        IOrderRepository orderRepository,
        ICartRepository cartRepository,
        IProductRepository productRepository,
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUserService,
        ILogger<OrderService> logger, ICacheService cacheService)
    {
        _orderRepository = orderRepository;
        _cartRepository = cartRepository;
        _productRepository = productRepository;
        _unitOfWork = unitOfWork;
        _currentUserService = currentUserService;
        _logger = logger;
        _cacheService = cacheService;
    }

    private int GetCurrentUserId()
    {
        return _currentUserService.UserId
               ?? throw new UnauthorizedAccessException(
                   "Kullanıcı kimliği bulunamadı.");
    }

    private async Task InvalidateProductCachesAsync(Order order)

    {
        var productIds = order.OrderItems
            .Select(x => x.ProductId)
            .Distinct();

        foreach (var productId in productIds)

        {
            await _cacheService.RemoveAsync(
                CacheKeys.Product(productId));
        }
    }

    private static string GenerateOrderNumber()

    {
        return $"ORD-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid():N}";
    }

    private static OrderResponseDto MapToOrderResponse(Order order)

    {
        return new OrderResponseDto

        {
            Id = order.Id,

            UserId = order.UserId,

            OrderNumber = order.OrderNumber,

            TotalAmount = order.TotalAmount,

            Status = order.Status.ToString(),

            CreatedAt = order.CreatedAt,

            UpdatedAt = order.UpdatedAt,

            CancelledAt = order.CancelledAt,

            Items = order.OrderItems.Select(item =>
                new OrderItemResponseDto

                {
                    Id = item.Id,

                    ProductId = item.ProductId,

                    ProductName = item.ProductName,

                    Quantity = item.Quantity,

                    UnitPrice = item.UnitPrice,
                }).ToList()
        };
    }

    public async Task<OrderResponseDto> CreateOrderAsync()
    {
        var userId = GetCurrentUserId();

        await _unitOfWork.BeginTransactionAsync();

        try
        {
            await _cartRepository.LockCartAsync(userId);

            var cart = await _cartRepository
                .GetByUserIdAsync(userId);

            if (cart is null || !cart.CartItems.Any())

                throw new ConflictException("Sepetiniz boş.");


            if (cart is null || !cart.CartItems.Any())
                throw new ConflictException("Sepetiniz boş.");

            var now = DateTime.UtcNow;

            var order = new Order
            {
                UserId = userId,
                OrderNumber = GenerateOrderNumber(),
                Status = OrderStatus.Pending,
                CreatedAt = now
            };

            foreach (var cartItem in cart.CartItems
                         .OrderBy(x => x.ProductId))
            {
                var product = cartItem.Product;

                var stockUpdated = await _productRepository
                    .DecreaseStockAsync(
                        product.Id,
                        cartItem.Quantity);

                if (!stockUpdated)
                    throw new ConflictException(
                        $"{product.Name} için yeterli stok bulunmuyor.");

                var orderItem = new OrderItem
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    Quantity = cartItem.Quantity,
                    UnitPrice = product.Price
                };

                order.OrderItems.Add(orderItem);
            }

            order.TotalAmount = order.OrderItems
                .Sum(x => x.TotalPrice);

            await _orderRepository.AddAsync(order);

            _cartRepository.ClearItems(cart);

            cart.CartItems.Clear();
            cart.UpdatedAt = now;

            await _unitOfWork.SaveChangesAsync();

            await _unitOfWork.CommitTransactionAsync();

            await InvalidateProductCachesAsync(order);

            _logger.LogInformation(
                "Order created. OrderId: {OrderId}, UserId: {UserId}",
                order.Id,
                userId);

            return MapToOrderResponse(order);
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync();
            throw;
        }
    }

    public async Task<List<OrderResponseDto>> GetMyOrdersAsync()
    {
        var userId = GetCurrentUserId();

        var orders = await _orderRepository
            .GetByUserIdAsync(userId);

        return orders.Select(MapToOrderResponse).ToList();
    }

    public async Task<List<OrderResponseDto>> GetAllOrdersAsync()
    {
        EnsureAdmin();

        var orders = await _orderRepository.GetAllAsync();

        return orders.Select(MapToOrderResponse).ToList();
    }

    public async Task<OrderResponseDto> GetOrderByIdAsync(int orderId)

    {
        var order = await _orderRepository.GetByIdAsync(orderId)
                    ?? throw new KeyNotFoundException("Sipariş bulunamadı.");

        EnsureOrderAccess(order);

        return MapToOrderResponse(order);
    }

    private void EnsureAdmin()

    {
        GetCurrentUserId();

        if (!_currentUserService.IsInRole(Roles.Admin))

            throw new ForbiddenException(
                "Bu işlem için yetkiniz bulunmuyor.");
    }

    private void EnsureOrderAccess(Order order)

    {
        var userId = GetCurrentUserId();

        if (_currentUserService.IsInRole(Roles.Admin))

            return;

        if (order.UserId != userId)

            throw new ForbiddenException(
                "Bu siparişe erişim yetkiniz bulunmuyor.");
    }

    private static bool IsValidStatusTransition(
        OrderStatus currentStatus,
        OrderStatus newStatus)

    {
        return currentStatus switch

        {
            OrderStatus.Pending =>
                newStatus is OrderStatus.Confirmed
                    or OrderStatus.Cancelled,

            OrderStatus.Confirmed =>
                newStatus is OrderStatus.Preparing
                    or OrderStatus.Cancelled,

            OrderStatus.Preparing =>
                newStatus is OrderStatus.Shipped
                    or OrderStatus.Cancelled,

            OrderStatus.Shipped =>
                newStatus is OrderStatus.Delivered,

            _ => false
        };
    }

    public async Task<OrderResponseDto> CancelOrderAsync(int orderId)
    {
        GetCurrentUserId();

        await _unitOfWork.BeginTransactionAsync();

        try
        {
            await _orderRepository.LockOrderAsync(orderId);

            var order = await _orderRepository.GetByIdAsync(orderId)
                        ?? throw new KeyNotFoundException("Sipariş bulunamadı.");

            EnsureOrderAccess(order);

            if (!IsValidStatusTransition(
                    order.Status, OrderStatus.Cancelled))
            {
                throw new ConflictException(
                    "Bu sipariş mevcut durumunda iptal edilemez.");
            }

            foreach (var item in order.OrderItems
                         .OrderBy(x => x.ProductId))
            {
                var stockUpdated = await _productRepository
                    .IncreaseStockAsync(
                        item.ProductId,
                        item.Quantity);

                if (!stockUpdated)
                    throw new ConflictException(
                        "Stok iadesi gerçekleştirilemedi.");
            }

            var now = DateTime.UtcNow;

            order.Status = OrderStatus.Cancelled;
            order.CancelledAt = now;
            order.UpdatedAt = now;

            await _unitOfWork.SaveChangesAsync();

            await _unitOfWork.CommitTransactionAsync();

            _logger.LogInformation(
                "Order cancelled. OrderId: {OrderId}",
                order.Id);

            return MapToOrderResponse(order);
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync();
            throw;
        }
    }

    public async Task<OrderResponseDto> UpdateOrderStatusAsync(
        int orderId,
        UpdateOrderStatusDto dto)
    {
        EnsureAdmin();

        if (dto.Status == OrderStatus.Cancelled)
            return await CancelOrderAsync(orderId);

        await _unitOfWork.BeginTransactionAsync();

        try
        {
            await _orderRepository.LockOrderAsync(orderId);

            var order = await _orderRepository.GetByIdAsync(orderId)
                        ?? throw new KeyNotFoundException(
                            "Sipariş bulunamadı.");

            if (!IsValidStatusTransition(order.Status, dto.Status))
                throw new ConflictException(
                    "Geçersiz sipariş durum geçişi.");

            var previousStatus = order.Status;

            order.Status = dto.Status;
            order.UpdatedAt = DateTime.UtcNow;

            await _unitOfWork.SaveChangesAsync();

            await _unitOfWork.CommitTransactionAsync();

            _logger.LogInformation(
                "Order status updated. OrderId: {OrderId}, " +
                "PreviousStatus: {PreviousStatus}, NewStatus: {NewStatus}",
                order.Id,
                previousStatus,
                order.Status);

            return MapToOrderResponse(order);
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync();
            throw;
        }
    }
}