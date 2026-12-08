using CommerceAPI.Application.Interfaces.Repositories;
using CommerceAPI.Domain.Entities;
using CommerceAPI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CommerceAPI.Infrastructure.Repositories;

public class RefreshTokenRepository : IRefreshTokenRepository
{
    private readonly AppDbContext _context;

    public RefreshTokenRepository(AppDbContext context)
    {
        _context = context;
    }

    public Task<RefreshToken?> GetByTokenHashAsync(string tokenHash)
    {
        return _context.RefreshTokens
            .AsNoTracking()
            .Include(x => x.User)
            .FirstOrDefaultAsync(x => x.TokenHash == tokenHash);
    }

    public async Task AddAsync(RefreshToken refreshToken)
    {
        await _context.RefreshTokens.AddAsync(refreshToken);
    }

    public async Task<bool> RevokeAsync(int id)
    {
        var now = DateTime.UtcNow;

        var affectedRows = await _context.RefreshTokens
            .Where(x => x.Id == id
                        && x.RevokedAt == null
                        && x.ExpiresAt > now)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.RevokedAt, now));

        return affectedRows > 0;
    }
}