using ArchPZ.Domain.Ordering;

namespace ArchPZ.Application.Persistence;

/// <summary>
/// Колекція замовлень з погляду Application. Інтерфейс - тут, реалізація - в Infrastructure.
/// Методи названо мовою предметної області, без деталей ORM.
/// </summary>
public interface IOrderRepository
{
    Task AddAsync(Order order, CancellationToken ct);
    Task<Order?> GetByIdAsync(Guid id, CancellationToken ct);
}
