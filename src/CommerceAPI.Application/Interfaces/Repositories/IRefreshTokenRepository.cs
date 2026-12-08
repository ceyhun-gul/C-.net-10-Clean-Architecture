using CommerceAPI.Domain.Entities;

namespace CommerceAPI.Application.Interfaces.Repositories;

public interface IRefreshTokenRepository
{
    Task<RefreshToken?> GetByTokenHashAsync(string tokenHash);

    Task AddAsync(RefreshToken refreshToken);

    Task<bool> RevokeAsync(int id);
}