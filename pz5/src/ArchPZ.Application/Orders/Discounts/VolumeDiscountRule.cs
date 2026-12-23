using ArchPZ.Domain.Ordering;

namespace ArchPZ.Application.Orders.Discounts;

/// <summary>5% для замовлень від 1000.</summary>
public sealed class VolumeDiscountRule : IDiscountRule
{
    public Money Calculate(Order order) =>
        order.Subtotal.Amount >= 1000 ? new Money(order.Subtotal.Amount * 0.05m, order.Subtotal.Currency) : Money.Zero;
}
