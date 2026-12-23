using ArchPZ.Application.Customers;
using ArchPZ.Application.Events;
using ArchPZ.Application.Orders.CreateOrder;
using ArchPZ.Application.Persistence;
using ArchPZ.Domain.Ordering;
using Microsoft.EntityFrameworkCore;

namespace ArchPZ.Application.Orders;

/// <summary>
/// Прикладний сервіс замовлень. Свідомо простий "перший варіант": бізнес-правила живуть у Domain,
/// але сервіс сам створює калькулятор знижки й сам ходить у БД. Сповіщення винесено в обробник події.
/// </summary>
public sealed class OrderApplicationService(ShopDbContext db, ICustomerDirectory customers, IEventDispatcher events)
{
    public async Task<Order> CreateAsync(CreateOrderCommand command, CancellationToken ct)
    {
        if (!await customers.ExistsAsync(command.CustomerId, ct))
            throw new CustomerNotFoundException(command.CustomerId);

        var items = (command.Items ?? []).Select(i => new OrderItem(i.ProductName, i.Quantity, new Money(i.UnitPrice)));
        var order = Order.Create(command.CustomerId, items, DateTime.UtcNow);

        var discount = new DiscountCalculator().Calculate(order);
        order.ApplyDiscount(discount);

        db.Orders.Add(order);
        await db.SaveChangesAsync(ct);

        // Лише повідомляємо про факт; хто і як реагує - вирішують обробники, сервіс їх не знає.
        await events.DispatchAsync(order.DomainEvents, ct);
        order.ClearDomainEvents();

        return order;
    }

    public async Task<Order> GetByIdAsync(Guid id, CancellationToken ct) =>
        await db.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == id, ct)
        ?? throw new OrderNotFoundException(id);

    public async Task CancelAsync(Guid id, CancellationToken ct)
    {
        var order = await db.Orders.FirstOrDefaultAsync(o => o.Id == id, ct)
            ?? throw new OrderNotFoundException(id);
        order.Cancel();
        await db.SaveChangesAsync(ct);
    }
}
