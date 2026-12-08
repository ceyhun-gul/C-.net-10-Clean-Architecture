using CommerceAPI.Application.Interfaces.Repositories;
using CommerceAPI.Domain.Entities;
using CommerceAPI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CommerceAPI.Infrastructure.Repositories;

public class UserRepository : IUserRepository
{
    private readonly AppDbContext _context;

    public UserRepository(AppDbContext context)

    {
        _context = context;
    }

    public Task<User?> GetByIdAsync(int id)
    {
        return _context.Users.FirstOrDefaultAsync(user => user.Id == id);
    }

    public Task<User?> GetByEmailAsync(string email)
    {
        return _context.Users.FirstOrDefaultAsync(user => user.Email == email);
    }

    public Task<bool> ExistsByEmailAsync(string email)
    {
        return _context.Users.AnyAsync(user => user.Email == email);
    }

    public async Task AddAsync(User user)

    {
        await _context.Users.AddAsync(user);
    }
}