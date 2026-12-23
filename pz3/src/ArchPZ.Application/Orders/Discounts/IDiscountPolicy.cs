using ArchPZ.Domain.Ordering;

namespace ArchPZ.Application.Orders.Discounts;

/// <summary>Абстракція, від якої залежить сервіс замовлень (DIP): він не знає, як саме рахується знижка.</summary>
public interface IDiscountPolicy
{
    Money Calculate(Order order);
}
