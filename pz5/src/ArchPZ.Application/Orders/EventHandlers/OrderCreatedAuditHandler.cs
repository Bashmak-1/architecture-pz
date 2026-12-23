using ArchPZ.Application.Events;
using ArchPZ.Domain.Ordering.Events;

namespace ArchPZ.Application.Orders.EventHandlers;

/// <summary>Реакція "записати в аудит". Додавання таких обробників не змінює код створення замовлення.</summary>
public sealed class OrderCreatedAuditHandler : DomainEventHandler<OrderCreated>
{
    protected override Task HandleAsync(OrderCreated e, CancellationToken ct)
    {
        Console.WriteLine($"[AUDIT] {e.OccurredAtUtc:O} order={e.OrderId} customer={e.CustomerId} created");
        return Task.CompletedTask;
    }
}
