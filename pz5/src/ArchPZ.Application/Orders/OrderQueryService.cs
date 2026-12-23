using ArchPZ.Application.Persistence;
using ArchPZ.Domain.Ordering;

namespace ArchPZ.Application.Orders;

/// <summary>Читання замовлень винесено з сервісу команд: окрема відповідальність (SRP).</summary>
public sealed class OrderQueryService(IOrderRepository orders)
{
    public async Task<Order> GetByIdAsync(Guid id, CancellationToken ct) =>
        await orders.GetByIdAsync(id, ct) ?? throw new OrderNotFoundException(id);
}
