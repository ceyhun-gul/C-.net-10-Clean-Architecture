using CommerceAPI.Application.DTOs.Cart;

namespace CommerceAPI.Application.Interfaces.Services;

public interface ICartService
{
    Task<CartResponseDto> GetCartAsync();

    Task<CartResponseDto> AddItemAsync(AddCartItemDto dto);

    Task<CartResponseDto> UpdateItemAsync(
        int productId, UpdateCartItemDto dto);

    Task<CartResponseDto> RemoveItemAsync(int productId);

    Task ClearCartAsync();
}