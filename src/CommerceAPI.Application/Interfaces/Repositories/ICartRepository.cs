using CommerceAPI.Domain.Entities;

namespace CommerceAPI.Application.Interfaces.Repositories;

public interface ICartRepository

{
    Task<Cart?> GetByUserIdAsync(int userId);

    Task AddAsync(Cart cart);

    Task AddItemAsync(CartItem cartItem);

    void RemoveItem(CartItem cartItem);

    void ClearItems(Cart cart);

    Task LockCartAsync(int userId);
}