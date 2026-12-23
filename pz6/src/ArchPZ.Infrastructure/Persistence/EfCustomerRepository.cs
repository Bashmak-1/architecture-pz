using ArchPZ.Application.Customers;
using ArchPZ.Domain.Customers;
using Microsoft.EntityFrameworkCore;

namespace ArchPZ.Infrastructure.Persistence;

public sealed class EfCustomerRepository(ShopDbContext db) : ICustomerRepository
{
    public async Task AddAsync(Customer customer, CancellationToken ct) => await db.Customers.AddAsync(customer, ct);

    public Task<bool> ExistsAsync(Guid customerId, CancellationToken ct) =>
        db.Customers.AnyAsync(c => c.Id == customerId, ct);
}
