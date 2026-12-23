using ArchPZ.Domain.Common;

namespace ArchPZ.Domain.Customers;

/// <summary>
/// Агрегат bounded context Customers: хто такий клієнт і як з ним зв'язатися.
/// Про замовлення, позиції чи знижки цей контекст нічого не знає.
/// </summary>
public sealed class Customer : Entity
{
    private Customer() { Name = string.Empty; Email = string.Empty; } // для ORM

    public Customer(string name, string email)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new DomainRuleException("Ім'я клієнта обов'язкове.");
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@')) throw new DomainRuleException("Email клієнта некоректний.");
        Name = name.Trim();
        Email = email.Trim();
    }

    public string Name { get; private set; }
    public string Email { get; private set; }
}
