using ArchPZ.Application.Orders.Dto;
using ArchPZ.Domain.Ordering;

namespace ArchPZ.Application.Orders;

/// <summary>
/// Ручний мапер. Свідомо без AutoMapper: з версії 15 він комерційний (ліцензія з ключем),
/// а для кількох простих перетворень явний код прозоріший і не додає залежностей.
/// </summary>
public sealed class OrderMapper : IOrderMapper
{
    public OrderDto ToDto(Order order) => new(
        order.Id,
        order.CustomerId,
        order.Status.ToString(),
        order.CreatedAtUtc,
        order.Items.Select(i => new OrderItemDto(i.ProductName, i.Quantity, i.UnitPrice.Amount, i.LineTotal.Amount)).ToList(),
        order.Subtotal.Amount,
        order.Discount.Amount,
        order.Total.Amount,
        order.Total.Currency);

    public OrderCreatedDto ToCreatedDto(Order order) =>
        new(order.Id, order.Status.ToString(), order.Total.Amount, order.Total.Currency);
}
