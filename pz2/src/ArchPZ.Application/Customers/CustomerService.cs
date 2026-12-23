using ArchPZ.Application.Persistence;
using ArchPZ.Domain.Customers;

namespace ArchPZ.Application.Customers;

/// <summary>Use-case bounded context Customers: реєстрація клієнта.</summary>
public sealed class CustomerService(ShopDbContext db)
{
    public async Task<Customer> RegisterAsync(RegisterCustomerCommand command, CancellationToken ct)
    {
        var customer = new Customer(command.Name, command.Email);
        db.Customers.Add(customer);
        await db.SaveChangesAsync(ct);
        return customer;
    }
}
