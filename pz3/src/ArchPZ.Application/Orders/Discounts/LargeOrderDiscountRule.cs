using ArchPZ.Domain.Ordering;

namespace ArchPZ.Application.Orders.Discounts;

/// <summary>10% для замовлень від 5000.</summary>
public sealed class LargeOrderDiscountRule : IDiscountRule
{
    public Money Calculate(Order order) =>
        order.Subtotal.Amount >= 5000 ? new Money(order.Subtotal.Amount * 0.10m, order.Subtotal.Currency) : Money.Zero;
}
