using CommerceAPI.Application.Interfaces.Repositories;
using CommerceAPI.Domain.Entities;
using CommerceAPI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CommerceAPI.Infrastructure.Repositories;

public class OrderRepository : IOrderRepository
{
    private readonly AppDbContext _context;

    public OrderRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Order?> GetByIdAsync(int id)
    {
        return await _context.Orders
            .Include(x => x.OrderItems)
            .FirstOrDefaultAsync(x => x.Id == id);
    }

    public async Task<List<Order>> GetByUserIdAsync(int userId)
    {
        return await _context.Orders
            .AsNoTracking()
            .Include(x => x.OrderItems)
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();
    }

    public async Task<List<Order>> GetAllAsync()
    {
        return await _context.Orders
            .AsNoTracking()
            .Include(x => x.OrderItems)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();
    }

    public async Task AddAsync(Order order)
    {
        await _context.Orders.AddAsync(order);
    }
    
    public async Task LockOrderAsync(int orderId)

    {

        await _context.Database.ExecuteSqlInterpolatedAsync(

            $"""

             SELECT 1 FROM "Orders"

             WHERE "Id" = {orderId}

             FOR UPDATE

             """);

    }
}