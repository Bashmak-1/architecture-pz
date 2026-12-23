using ArchPZ.Application.Customers;
using ArchPZ.Application.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ArchPZ.Infrastructure.Customers;

/// <summary>Реалізація контракту ICustomerDirectory: перевірка наявності клієнта в БД.</summary>
public sealed class CustomerDirectory(ShopDbContext db) : ICustomerDirectory
{
    public Task<bool> ExistsAsync(Guid customerId, CancellationToken ct) =>
        db.Customers.AnyAsync(c => c.Id == customerId, ct);
}
