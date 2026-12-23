using ArchPZ.Application.Customers;
using ArchPZ.Application.Events;
using ArchPZ.Application.Orders.CreateOrder;
using ArchPZ.Application.Orders.Discounts;
using ArchPZ.Application.Persistence;
using ArchPZ.Domain.Ordering;
using Microsoft.EntityFrameworkCore;

namespace ArchPZ.Application.Orders;

/// <summary>
/// Сервіс команд над замовленнями (створити, скасувати). Знижка - через абстракцію IDiscountPolicy,
/// сповіщення - через події, читання - в OrderQueryService.
/// </summary>
public sealed class OrderApplicationService(
    ShopDbContext db, ICustomerDirectory customers, IDiscountPolicy discounts, IEventDispatcher events,
    TimeProvider clock)
{
    public async Task<Order> CreateAsync(CreateOrderCommand command, CancellationToken ct)
    {
        if (!await customers.ExistsAsync(command.CustomerId, ct))
            throw new CustomerNotFoundException(command.CustomerId);

        var items = (command.Items ?? []).Select(i => new OrderItem(i.ProductName, i.Quantity, new Money(i.UnitPrice)));
        var order = Order.Create(command.CustomerId, items, clock.GetUtcNow().UtcDateTime);
        order.ApplyDiscount(discounts.Calculate(order));

        db.Orders.Add(order);
        await db.SaveChangesAsync(ct);

        await events.DispatchAsync(order.DomainEvents, ct);
        order.ClearDomainEvents();
        return order;
    }

    public async Task CancelAsync(Guid id, CancellationToken ct)
    {
        var order = await db.Orders.FirstOrDefaultAsync(o => o.Id == id, ct)
            ?? throw new OrderNotFoundException(id);
        order.Cancel();
        await db.SaveChangesAsync(ct);
    }
}
