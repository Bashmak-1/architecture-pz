using ArchPZ.Domain.Common;
using ArchPZ.Domain.Ordering.Events;

namespace ArchPZ.Domain.Ordering;

/// <summary>
/// Корінь агрегату Order (bounded context Ordering). На клієнта посилається лише за CustomerId —
/// сутність Customer належить іншому контексту (Customers) і сюди не підключається.
/// </summary>
public sealed class Order : Entity
{
    private readonly List<OrderItem> _items = [];

    private Order() { Discount = Money.Zero; } // для ORM

    public Guid CustomerId { get; private set; }
    public OrderStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public Money Discount { get; private set; }
    public IReadOnlyCollection<OrderItem> Items => _items;

    public Money Subtotal => _items.Aggregate(Money.Zero, (sum, item) => sum.Add(item.LineTotal));
    public Money Total => Subtotal.Subtract(Discount);

    public static Order Create(Guid customerId, IEnumerable<OrderItem> items, DateTime createdAtUtc)
    {
        if (customerId == Guid.Empty) throw new DomainRuleException("Замовлення має належати клієнту.");
        var order = new Order { CustomerId = customerId, CreatedAtUtc = createdAtUtc, Status = OrderStatus.Created };
        order._items.AddRange(items);
        if (order._items.Count == 0) throw new DomainRuleException("Замовлення має містити хоча б одну позицію.");
        order.Raise(new OrderCreated(order.Id, customerId, createdAtUtc));
        return order;
    }

    public void ApplyDiscount(Money discount)
    {
        if (Status != OrderStatus.Created) throw new DomainRuleException("Знижку можна застосувати лише до нового замовлення.");
        if (discount.Amount > Subtotal.Amount) throw new DomainRuleException("Знижка не може перевищувати суму замовлення.");
        Discount = discount;
    }

    public void Cancel()
    {
        if (Status == OrderStatus.Cancelled) throw new DomainRuleException("Замовлення вже скасовано.");
        Status = OrderStatus.Cancelled;
    }
}
