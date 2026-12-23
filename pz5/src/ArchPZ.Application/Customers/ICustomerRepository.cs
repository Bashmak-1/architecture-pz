using ArchPZ.Domain.Customers;

namespace ArchPZ.Application.Customers;

/// <summary>Репозиторій контексту Customers. Контракт для Ordering (ICustomerDirectory) - його вужча частина.</summary>
public interface ICustomerRepository : ICustomerDirectory
{
    Task AddAsync(Customer customer, CancellationToken ct);
}
