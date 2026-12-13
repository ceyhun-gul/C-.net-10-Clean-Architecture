using CommerceAPI.Application.Interfaces.Repositories;
using CommerceAPI.Domain.Entities;
using CommerceAPI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CommerceAPI.Infrastructure.Repositories;

public class CartRepository : ICartRepository
{
    private readonly AppDbContext _context;

    public CartRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Cart?> GetByUserIdAsync(int userId)
    {
        return await _context.Carts
            .Include(x => x.CartItems)
            .ThenInclude(x => x.Product)
            .FirstOrDefaultAsync(x => x.UserId == userId);
    }

    public async Task AddAsync(Cart cart)
    {
        await _context.Carts.AddAsync(cart);
    }

    public async Task AddItemAsync(CartItem cartItem)
    {
        await _context.CartItems.AddAsync(cartItem);
    }

    public void RemoveItem(CartItem cartItem)
    {
        _context.CartItems.Remove(cartItem);
    }

    public void ClearItems(Cart cart)
    {
        _context.CartItems.RemoveRange(cart.CartItems);
    }

    public async Task LockCartAsync(int userId)

    {
        await _context.Database.ExecuteSqlInterpolatedAsync(
            $"""

             SELECT 1 FROM "Users"

             WHERE "Id" = {userId}

             FOR UPDATE

             """);
    }
}