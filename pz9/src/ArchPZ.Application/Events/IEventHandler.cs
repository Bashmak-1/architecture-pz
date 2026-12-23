using ArchPZ.Domain.Common;

namespace ArchPZ.Application.Events;

/// <summary>Споживач подій. Диспетчер отримує всі обробники й сам обирає тих, хто вміє обробити подію.</summary>
public interface IEventHandler
{
    bool CanHandle(IDomainEvent domainEvent);
    Task HandleAsync(IDomainEvent domainEvent, CancellationToken ct);
}

/// <summary>Базовий клас типізованого обробника: одна подія - одна відповідальність.</summary>
public abstract class DomainEventHandler<TEvent> : IEventHandler where TEvent : IDomainEvent
{
    public bool CanHandle(IDomainEvent domainEvent) => domainEvent is TEvent;

    public Task HandleAsync(IDomainEvent domainEvent, CancellationToken ct) => HandleAsync((TEvent)domainEvent, ct);

    protected abstract Task HandleAsync(TEvent domainEvent, CancellationToken ct);
}
