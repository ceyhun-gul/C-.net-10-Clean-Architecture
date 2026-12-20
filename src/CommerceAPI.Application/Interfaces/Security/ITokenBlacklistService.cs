namespace CommerceAPI.Application.Interfaces.Security;

public interface ITokenBlacklistService
{
    Task RevokeAsync(
        string tokenId,
        TimeSpan expiration);

    Task<bool> IsRevokedAsync(string tokenId);
}