using CommerceAPI.Application.Interfaces.Security;
using StackExchange.Redis;

namespace CommerceAPI.Infrastructure.Security;

public class RedisTokenBlacklistService
    : ITokenBlacklistService
{
    private readonly IDatabase _database;

    public RedisTokenBlacklistService(
        IConnectionMultiplexer redis)
    {
        _database = redis.GetDatabase();
    }

    public async Task RevokeAsync(
        string tokenId,
        TimeSpan expiration)
    {
        if (expiration <= TimeSpan.Zero)
            return;

        await _database.StringSetAsync(
            GetKey(tokenId),
            "revoked",
            expiration);
    }

    public async Task<bool> IsRevokedAsync(string tokenId)
    {
        return await _database.KeyExistsAsync(
            GetKey(tokenId));
    }

    private static string GetKey(string tokenId)
    {
        return $"commerce:auth:blacklist:{tokenId}";
    }
}