using System.Text.Json;
using ArchPZ.Application.Caching;
using Enyim.Caching;
using Microsoft.Extensions.Logging;

namespace ArchPZ.Infrastructure.Caching;

/// <summary>
/// Реалізація ICache поверх Memcached (клієнт EnyimMemcachedCore). Значення зберігаються як JSON-рядок.
/// Будь-який збій кешу (сервер недоступний, таймаут) логується й трактується як промах,
/// щоб читання продовжувало працювати з БД.
/// </summary>
public sealed class MemcachedCache(IMemcachedClient client, ILogger<MemcachedCache> logger) : ICache
{
    public async Task<T?> GetAsync<T>(string key, CancellationToken ct) where T : class
    {
        try
        {
            var result = await client.GetAsync<string>(key);
            return result.Success && result.Value is { } json ? JsonSerializer.Deserialize<T>(json) : null;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Кеш недоступний при читанні ключа {Key}, працюємо без кешу", key);
            return null;
        }
    }

    public async Task SetAsync<T>(string key, T value, int ttlSeconds, CancellationToken ct) where T : class
    {
        try { await client.SetAsync(key, JsonSerializer.Serialize(value), ttlSeconds); }
        catch (Exception ex) { logger.LogWarning(ex, "Кеш недоступний при записі ключа {Key}", key); }
    }

    public async Task RemoveAsync(string key, CancellationToken ct)
    {
        try { await client.RemoveAsync(key); }
        catch (Exception ex) { logger.LogWarning(ex, "Кеш недоступний при видаленні ключа {Key}", key); }
    }
}
