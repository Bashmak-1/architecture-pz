using ArchPZ.Domain.Ordering;

namespace ArchPZ.Application.Orders.Discounts;

/// <summary>Застосовується найвигідніша для клієнта знижка з усіх правил (як і раніше, знижки не складаються).</summary>
public sealed class DiscountPolicy(IEnumerable<IDiscountRule> rules) : IDiscountPolicy
{
    public Money Calculate(Order order) =>
        rules.Select(r => r.Calculate(order)).DefaultIfEmpty(Money.Zero).MaxBy(m => m.Amount)!;
}
