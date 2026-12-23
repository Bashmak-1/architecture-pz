using ArchPZ.Application.Persistence;

namespace ArchPZ.Infrastructure.Persistence;

/// <summary>
/// Unit of Work поверх DbContext: контекст відстежує зміни всіх сутностей, а SaveChanges
/// записує їх однією транзакцією (або всі, або жодної).
/// </summary>
public sealed class EfUnitOfWork(ShopDbContext db) : IUnitOfWork
{
    public Task SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
