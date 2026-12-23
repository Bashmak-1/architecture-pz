using ArchPZ.Application.Caching;
using ArchPZ.Application.Customers;
using ArchPZ.Application.Events;
using ArchPZ.Application.Orders.CreateOrder;
using ArchPZ.Application.Orders.Discounts;
using ArchPZ.Application.Orders.Dto;
using ArchPZ.Application.Persistence;
using ArchPZ.Domain.Ordering;

namespace ArchPZ.Application.Orders;

/// <summary>
/// Сервіс команд над замовленнями (створити, скасувати). Приймає команди, повертає DTO (доменні сутності не виходять за межі Application). Працює лише з абстракціями:
/// IOrderRepository та IUnitOfWork замість прямого доступу до ORM.
/// </summary>
public sealed class OrderApplicationService(
    IOrderRepository orders, IUnitOfWork unitOfWork, ICustomerDirectory customers,
    IDiscountPolicy discounts, IEventDispatcher events, TimeProvider clock, IOrderMapper mapper,
    ICache cache)
{
    public async Task<OrderCreatedDto> CreateAsync(CreateOrderCommand command, CancellationToken ct)
    {
        if (!await customers.ExistsAsync(command.CustomerId, ct))
            throw new CustomerNotFoundException(command.CustomerId);

        var items = (command.Items ?? []).Select(i => new OrderItem(i.ProductName, i.Quantity, new Money(i.UnitPrice)));
        var order = Order.Create(command.CustomerId, items, clock.GetUtcNow().UtcDateTime);
        order.ApplyDiscount(discounts.Calculate(order));

        await orders.AddAsync(order, ct);
        await unitOfWork.SaveChangesAsync(ct);

        await events.DispatchAsync(order.DomainEvents, ct);
        order.ClearDomainEvents();
        return mapper.ToCreatedDto(order);
    }

    public async Task CancelAsync(Guid id, CancellationToken ct)
    {
        var order = await orders.GetByIdAsync(id, ct) ?? throw new OrderNotFoundException(id);
        order.Cancel();
        // Зміни завантаженої сутності відстежує Unit of Work, окремий Update не потрібен.
        await unitOfWork.SaveChangesAsync(ct);

        // Дані змінилися: видаляємо застарілий запис, щоб наступне читання взяло свіже з БД.
        await cache.RemoveAsync(OrderCacheKeys.ById(id), ct);
    }
}
