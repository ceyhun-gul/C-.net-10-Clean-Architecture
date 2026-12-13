using CommerceAPI.Domain.Entities;

namespace CommerceAPI.Application.Interfaces.Repositories;

public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(int id);

    Task<List<Order>> GetByUserIdAsync(int userId);

    Task<List<Order>> GetAllAsync();

    Task AddAsync(Order order);
    
    Task LockOrderAsync(int orderId);
}