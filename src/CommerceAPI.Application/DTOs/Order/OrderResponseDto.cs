namespace CommerceAPI.Application.DTOs.Order;

public class OrderResponseDto
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public string OrderNumber { get; set; } = string.Empty;

    public decimal TotalAmount { get; set; }

    public string Status { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public DateTime? CancelledAt { get; set; }

    public List<OrderItemResponseDto> Items { get; set; } = new();
}