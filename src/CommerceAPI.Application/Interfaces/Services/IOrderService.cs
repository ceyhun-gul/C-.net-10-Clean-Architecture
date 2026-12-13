using CommerceAPI.Application.DTOs.Order;

namespace CommerceAPI.Application.Interfaces.Services;

public interface IOrderService
{
    Task<OrderResponseDto> CreateOrderAsync();

    Task<List<OrderResponseDto>> GetMyOrdersAsync();

    Task<OrderResponseDto> GetOrderByIdAsync(int orderId);

    Task<List<OrderResponseDto>> GetAllOrdersAsync();

    Task<OrderResponseDto> CancelOrderAsync(int orderId);

    Task<OrderResponseDto> UpdateOrderStatusAsync(
        int orderId,
        UpdateOrderStatusDto dto);
}