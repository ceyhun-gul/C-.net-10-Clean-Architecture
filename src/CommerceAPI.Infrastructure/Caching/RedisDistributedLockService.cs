using CommerceAPI.Application.Interfaces.Services;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace CommerceAPI.Infrastructure.Caching;

public class RedisDistributedLockService : IDistributedLockService
{
    private readonly IDatabase _database;
    private readonly ILogger<RedisDistributedLockService> _logger;

    public RedisDistributedLockService(
        IConnectionMultiplexer redis,
        ILogger<RedisDistributedLockService> logger)
    {
        _database = redis.GetDatabase();
        _logger = logger;
    }

    public async Task<bool> AcquireAsync(
        string key,
        string token,
        TimeSpan expiration)
    {
        try
        {
            return await _database.LockTakeAsync(
                $"commerce:{key}",
                token,
                expiration);
        }
        catch (Exception ex) when (
            ex is RedisException or TimeoutException)
        {
            _logger.LogWarning(
                ex,
                "Lock acquisition failed. Key: {LockKey}",
                key);

            return false;
        }
    }

    public async Task<bool> ReleaseAsync(
        string key,
        string token)
    {
        try
        {
            return await _database.LockReleaseAsync(
                $"commerce:{key}",
                token);
        }
        catch (Exception ex) when (
            ex is RedisException or TimeoutException)
        {
            _logger.LogWarning(
                ex,
                "Lock release failed. Key: {LockKey}",
                key);

            return false;
        }
    }
}