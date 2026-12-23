namespace ArchPZ.Domain.Common;

/// <summary>Базова сутність: ідентичність визначається Id, а не значеннями полів.</summary>
public abstract class Entity
{
    private readonly List<IDomainEvent> _domainEvents = [];

    public Guid Id { get; protected set; } = Guid.NewGuid();

    /// <summary>Події, що виникли в агрегаті й ще не опубліковані.</summary>
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents;

    protected void Raise(IDomainEvent domainEvent) => _domainEvents.Add(domainEvent);

    public void ClearDomainEvents() => _domainEvents.Clear();
}
