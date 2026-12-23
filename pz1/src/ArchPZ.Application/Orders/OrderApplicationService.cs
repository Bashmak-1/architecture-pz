using ArchPZ.Application.Customers;
using ArchPZ.Application.Notifications;
using ArchPZ.Application.Orders.CreateOrder;
using ArchPZ.Application.Persistence;
using ArchPZ.Domain.Ordering;
using Microsoft.EntityFrameworkCore;

namespace ArchPZ.Application.Orders;

/// <summary>
/// Прикладний сервіс замовлень. Свідомо простий "перший варіант": бізнес-правила живуть у Domain,
/// але сервіс сам створює допоміжні об'єкти, сам ходить у БД і сам надсилає сповіщення.
/// </summary>
public sealed class OrderApplicationService(ShopDbContext db, ICustomerDirectory customers)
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

        var message = $"Замовлення {order.Id} на суму {order.Total.Amount} {order.Total.Currency} створено";
        new EmailNotificationSender().Send(order.CustomerId.ToString(), "Нове замовлення", message);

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
