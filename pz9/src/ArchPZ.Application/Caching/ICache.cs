namespace ArchPZ.Application.Caching;

/// <summary>
/// Абстракція розподіленого кешу. Application не знає, що під нею Memcached.
/// Контракт: кеш - це оптимізація, а не джерело істини; його недоступність не повинна ламати операцію,
/// тому Get при збої повертає null (як промах), а Set/Remove збій ігнорують.
/// </summary>
public interface ICache
{
    Task<T?> GetAsync<T>(string key, CancellationToken ct) where T : class;

    /// <param name="ttlSeconds">Час життя запису в секундах; після нього запис зникає автоматично.</param>
    Task SetAsync<T>(string key, T value, int ttlSeconds, CancellationToken ct) where T : class;

    Task RemoveAsync(string key, CancellationToken ct);
}
