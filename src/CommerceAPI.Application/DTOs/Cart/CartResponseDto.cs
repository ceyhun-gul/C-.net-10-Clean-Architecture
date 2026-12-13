namespace CommerceAPI.Application.DTOs.Cart;

public class CartResponseDto
{
    public int Id { get; set; }

    public List<CartItemResponseDto> Items { get; set; } = new();

    public int TotalItems => Items.Sum(x => x.Quantity);

    public decimal TotalAmount => Items.Sum(x => x.TotalPrice);

    public DateTime? UpdatedAt { get; set; }
}