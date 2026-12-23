using ArchPZ.Domain.Common;

namespace ArchPZ.Domain.Ordering;

/// <summary>Позиція замовлення (частина агрегату Order, окремо не існує).</summary>
public sealed class OrderItem
{
    private OrderItem() { ProductName = string.Empty; UnitPrice = Money.Zero; } // для ORM

    public OrderItem(string productName, int quantity, Money unitPrice)
    {
        if (string.IsNullOrWhiteSpace(productName)) throw new DomainRuleException("Назва товару обов'язкова.");
        if (quantity < 1) throw new DomainRuleException("Кількість має бути не менше 1.");
        if (unitPrice.Amount <= 0) throw new DomainRuleException("Ціна товару має бути додатною.");
        ProductName = productName.Trim();
        Quantity = quantity;
        UnitPrice = unitPrice;
    }

    public string ProductName { get; private set; }
    public int Quantity { get; private set; }
    public Money UnitPrice { get; private set; }
    public Money LineTotal => UnitPrice.Multiply(Quantity);
}
