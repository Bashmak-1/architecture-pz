using ArchPZ.Application.Persistence;
using ArchPZ.Domain.Ordering;
using Microsoft.EntityFrameworkCore;

namespace ArchPZ.Application.Orders;

/// <summary>Читання замовлень винесено з сервісу команд: окрема відповідальність (SRP).</summary>
public sealed class OrderQueryService(ShopDbContext db)
{
    public async Task<Order> GetByIdAsync(Guid id, CancellationToken ct) =>
        await db.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == id, ct)
        ?? throw new OrderNotFoundException(id);
}
