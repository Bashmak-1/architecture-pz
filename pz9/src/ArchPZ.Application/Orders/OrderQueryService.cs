using ArchPZ.Application.Caching;
using ArchPZ.Application.Orders.Dto;
using ArchPZ.Application.Persistence;

namespace ArchPZ.Application.Orders;

/// <summary>
/// Читання замовлень з кешем (cache-aside): спершу кеш, при промаху - БД, результат кладемо в кеш.
/// Кешується лише операція читання; інвалідація - у OrderApplicationService після змін.
/// </summary>
public sealed class OrderQueryService(IOrderRepository orders, IOrderMapper mapper, ICache cache)
{
    /// <summary>Час життя запису в кеші, секунди: обмежує, як довго можна бачити застарілі дані.</summary>
    public const int CacheTtlSeconds = 60;

    public async Task<OrderDto> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var key = OrderCacheKeys.ById(id);

        var cached = await cache.GetAsync<OrderDto>(key, ct);
        if (cached is not null) return cached;

        var order = await orders.GetByIdAsync(id, ct) ?? throw new OrderNotFoundException(id);
        var dto = mapper.ToDto(order);
        await cache.SetAsync(key, dto, CacheTtlSeconds, ct);
        return dto;
    }
}
