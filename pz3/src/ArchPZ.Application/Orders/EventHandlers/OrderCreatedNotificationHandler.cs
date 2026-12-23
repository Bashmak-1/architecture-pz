using ArchPZ.Application.Events;
using ArchPZ.Application.Notifications;
using ArchPZ.Domain.Ordering.Events;

namespace ArchPZ.Application.Orders.EventHandlers;

/// <summary>Реакція "сповістити клієнта" на створення замовлення.</summary>
public sealed class OrderCreatedNotificationHandler(INotificationSender sender) : DomainEventHandler<OrderCreated>
{
    protected override Task HandleAsync(OrderCreated e, CancellationToken ct)
    {
        sender.Send(e.CustomerId.ToString(), "Нове замовлення", $"Замовлення {e.OrderId} створено");
        return Task.CompletedTask;
    }
}
