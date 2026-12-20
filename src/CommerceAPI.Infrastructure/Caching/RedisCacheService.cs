using System.Text.Json;
using CommerceAPI.Application.Interfaces.Services;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace CommerceAPI.Infrastructure.Caching;

public class RedisCacheService : ICacheService
{
    private readonly IDistributedCache _cache;
    private readonly ILogger<RedisCacheService> _logger;

    public RedisCacheService(
        IDistributedCache cache,
        ILogger<RedisCacheService> logger)

    {
        _cache = cache;

        _logger = logger;
    }

    public async Task<T?> GetAsync<T>(string key)

    {
        try

        {
            var cachedValue = await _cache.GetStringAsync(key);

            if (cachedValue is null)

                return default;

            return JsonSerializer.Deserialize<T>(cachedValue);
        }

        catch (Exception ex) when (
            ex is RedisException or TimeoutException or JsonException)

        {
            _logger.LogWarning(
                ex,
                "Cache read failed. Key: {CacheKey}",
                key);

            return default;
        }
    }

    public async Task SetAsync<T>(
        string key,
        T value,
        TimeSpan expiration)

    {
        try

        {
            var serializedValue = JsonSerializer.Serialize(value);

            var options = new DistributedCacheEntryOptions

            {
                AbsoluteExpirationRelativeToNow = expiration
            };

            await _cache.SetStringAsync(
                key,
                serializedValue,
                options);
        }

        catch (Exception ex) when (
            ex is RedisException or TimeoutException)

        {
            _logger.LogWarning(
                ex,
                "Cache write failed. Key: {CacheKey}",
                key);
        }
    }

    public async Task RemoveAsync(string key)

    {
        try

        {
            await _cache.RemoveAsync(key);
        }

        catch (Exception ex) when (
            ex is RedisException or TimeoutException)

        {
            _logger.LogWarning(
                ex,
                "Cache removal failed. Key: {CacheKey}",
                key);
        }
    }

    public async Task<bool> ExistsAsync(string key)

    {
        try

        {
            return await _cache.GetAsync(key) is not null;
        }

        catch (Exception ex) when (
            ex is RedisException or TimeoutException)

        {
            _logger.LogWarning(
                ex,
                "Cache existence check failed. Key: {CacheKey}",
                key);

            return false;
        }
    }
}