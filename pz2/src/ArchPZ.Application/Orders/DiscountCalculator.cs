using ArchPZ.Domain.Ordering;

namespace ArchPZ.Application.Orders;

/// <summary>Розрахунок знижки: від 1000 — 5%, від 5000 — 10%.</summary>
public sealed class DiscountCalculator
{
    public Money Calculate(Order order)
    {
        var subtotal = order.Subtotal.Amount;
        if (subtotal >= 5000) return new Money(subtotal * 0.10m, order.Subtotal.Currency);
        if (subtotal >= 1000) return new Money(subtotal * 0.05m, order.Subtotal.Currency);
        return Money.Zero;
    }
}
