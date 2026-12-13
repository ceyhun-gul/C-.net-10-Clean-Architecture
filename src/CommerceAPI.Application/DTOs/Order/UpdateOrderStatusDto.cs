using CommerceAPI.Domain.Enums;

namespace CommerceAPI.Application.DTOs.Order;

public class UpdateOrderStatusDto
{
    public OrderStatus Status { get; set; }
}