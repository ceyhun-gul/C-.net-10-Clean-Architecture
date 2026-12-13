using CommerceAPI.Application.DTOs.Cart;
using CommerceAPI.Application.Interfaces;
using CommerceAPI.Application.Interfaces.Repositories;
using CommerceAPI.Application.Interfaces.Security;
using CommerceAPI.Application.Interfaces.Services;
using CommerceAPI.Domain.Entities;
using Microsoft.Extensions.Logging;
using CommerceAPI.Application.Exceptions;

namespace CommerceAPI.Application.Services;

public class CartService : ICartService
{
    private readonly ICartRepository _cartRepository;
    private readonly IProductRepository _productRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILogger<CartService> _logger;

    public CartService(
        ICartRepository cartRepository,
        IProductRepository productRepository,
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUserService,
        ILogger<CartService> logger)
    {
        _cartRepository = cartRepository;
        _productRepository = productRepository;
        _unitOfWork = unitOfWork;
        _currentUserService = currentUserService;
        _logger = logger;
    }

    private int GetCurrentUserId()

    {
        return _currentUserService.UserId
               ?? throw new UnauthorizedAccessException(
                   "Kullanıcı kimliği bulunamadı.");
    }

    private static CartResponseDto MapToCartResponse(Cart cart)

    {
        return new CartResponseDto

        {
            Id = cart.Id,

            UpdatedAt = cart.UpdatedAt,

            Items = cart.CartItems.Select(item =>
                new CartItemResponseDto

                {
                    Id = item.Id,

                    ProductId = item.ProductId,

                    ProductName = item.Product.Name,

                    UnitPrice = item.Product.Price,

                    Quantity = item.Quantity,

                    AvailableStock = item.Product.Stock
                }).ToList()
        };
    }

    public async Task<CartResponseDto> GetCartAsync()

    {
        var userId = GetCurrentUserId();

        var cart = await _cartRepository
            .GetByUserIdAsync(userId);

        if (cart is null)

        {
            return new CartResponseDto();
        }

        return MapToCartResponse(cart);
    }


    public async Task<CartResponseDto> RemoveItemAsync(int productId)
    {
        var userId = GetCurrentUserId();

        return await ExecuteCartTransactionAsync(userId, async () =>
        {
            var cart = await _cartRepository.GetByUserIdAsync(userId)
                       ?? throw new KeyNotFoundException("Sepet bulunamadı.");

            var cartItem = cart.CartItems
                               .FirstOrDefault(x => x.ProductId == productId)
                           ?? throw new KeyNotFoundException("Sepette ürün bulunamadı.");

            _cartRepository.RemoveItem(cartItem);

            cart.CartItems.Remove(cartItem);
            cart.UpdatedAt = DateTime.UtcNow;

            await _unitOfWork.SaveChangesAsync();

            return MapToCartResponse(cart);
        });
    }

    public async Task ClearCartAsync()
    {
        var userId = GetCurrentUserId();

        await ExecuteCartTransactionAsync(userId, async () =>
        {
            var cart = await _cartRepository.GetByUserIdAsync(userId);

            if (cart is null || !cart.CartItems.Any())
                return false;

            _cartRepository.ClearItems(cart);

            cart.CartItems.Clear();
            cart.UpdatedAt = DateTime.UtcNow;

            await _unitOfWork.SaveChangesAsync();

            return true;
        });
    }

    private async Task<T> ExecuteCartTransactionAsync<T>(
        int userId,
        Func<Task<T>> action)

    {
        await _unitOfWork.BeginTransactionAsync();

        try

        {
            await _cartRepository.LockCartAsync(userId);

            var result = await action();

            await _unitOfWork.CommitTransactionAsync();

            return result;
        }

        catch

        {
            await _unitOfWork.RollbackTransactionAsync();

            throw;
        }
    }

    public async Task<CartResponseDto> AddItemAsync(
        AddCartItemDto dto)
    {
        var userId = GetCurrentUserId();

        return await ExecuteCartTransactionAsync(userId, async () =>
        {
            if (dto.Quantity <= 0)
                throw new ArgumentException("Miktar pozitif olmalıdır.");

            var product = await _productRepository
                              .GetProductByIdAsync(dto.ProductId)
                          ?? throw new KeyNotFoundException("Ürün bulunamadı.");

            var cart = await _cartRepository.GetByUserIdAsync(userId);

            var existingItem = cart?.CartItems
                .FirstOrDefault(x => x.ProductId == dto.ProductId);

            var totalQuantity = (long)(existingItem?.Quantity ?? 0)
                                + dto.Quantity;

            if (totalQuantity > product.Stock)
                throw new ConflictException("Yeterli stok bulunmuyor.");

            var now = DateTime.UtcNow;

            if (cart is null)
            {
                cart = new Cart
                {
                    UserId = userId,
                    CreatedAt = now
                };

                await _cartRepository.AddAsync(cart);
            }

            if (existingItem is not null)
            {
                existingItem.Quantity = (int)totalQuantity;
                existingItem.UpdatedAt = now;
            }
            else
            {
                var cartItem = new CartItem
                {
                    Cart = cart,
                    ProductId = product.Id,
                    Product = product,
                    Quantity = dto.Quantity,
                    CreatedAt = now
                };

                await _cartRepository.AddItemAsync(cartItem);
            }

            cart.UpdatedAt = now;

            await _unitOfWork.SaveChangesAsync();

            return MapToCartResponse(cart);
        });
    }

    public async Task<CartResponseDto> UpdateItemAsync(
        int productId,
        UpdateCartItemDto dto)
    {
        var userId = GetCurrentUserId();

        return await ExecuteCartTransactionAsync(userId, async () =>
        {
            if (dto.Quantity <= 0)
                throw new ArgumentException("Miktar pozitif olmalıdır.");

            var cart = await _cartRepository.GetByUserIdAsync(userId)
                       ?? throw new KeyNotFoundException("Sepet bulunamadı.");

            var cartItem = cart.CartItems
                               .FirstOrDefault(x => x.ProductId == productId)
                           ?? throw new KeyNotFoundException("Sepette ürün bulunamadı.");

            if (dto.Quantity > cartItem.Product.Stock)
                throw new ConflictException("Yeterli stok bulunmuyor.");

            var now = DateTime.UtcNow;

            cartItem.Quantity = dto.Quantity;
            cartItem.UpdatedAt = now;
            cart.UpdatedAt = now;

            await _unitOfWork.SaveChangesAsync();

            return MapToCartResponse(cart);
        });
    }
}