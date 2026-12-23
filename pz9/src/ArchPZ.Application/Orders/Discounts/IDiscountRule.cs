using ArchPZ.Domain.Ordering;

namespace ArchPZ.Application.Orders.Discounts;

/// <summary>Одне правило знижки. Нове правило = новий клас, наявний код не змінюється (OCP).</summary>
public interface IDiscountRule
{
    Money Calculate(Order order);
}
