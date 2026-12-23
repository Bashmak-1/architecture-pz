using ArchPZ.Application.Persistence;
using ArchPZ.Domain.Customers;

namespace ArchPZ.Application.Customers;

/// <summary>Use-case bounded context Customers: реєстрація клієнта.</summary>
public sealed class CustomerService(ICustomerRepository customers, IUnitOfWork unitOfWork)
{
    public async Task<CustomerDto> RegisterAsync(RegisterCustomerCommand command, CancellationToken ct)
    {
        var customer = new Customer(command.Name, command.Email);
        await customers.AddAsync(customer, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return new CustomerDto(customer.Id, customer.Name, customer.Email);
    }
}
