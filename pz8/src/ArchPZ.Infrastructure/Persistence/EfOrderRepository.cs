using ArchPZ.Application.Persistence;
using ArchPZ.Domain.Ordering;
using Microsoft.EntityFrameworkCore;

namespace ArchPZ.Infrastructure.Persistence;

/// <summary>EF-реалізація IOrderRepository. Лише доступ до даних, без бізнес-логіки; зберігає UnitOfWork.</summary>
public sealed class EfOrderRepository(ShopDbContext db) : IOrderRepository
{
    public async Task AddAsync(Order order, CancellationToken ct) => await db.Orders.AddAsync(order, ct);

    public Task<Order?> GetByIdAsync(Guid id, CancellationToken ct) =>
        db.Orders.FirstOrDefaultAsync(o => o.Id == id, ct);
}
