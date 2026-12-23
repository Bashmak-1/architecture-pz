using ArchPZ.Domain.Common;

namespace ArchPZ.Domain.Ordering.Events;

/// <summary>Факт: замовлення створено. Лише мінімум даних - обробники за потреби дізнаються решту самі.</summary>
public sealed record OrderCreated(Guid OrderId, Guid CustomerId, DateTime OccurredAtUtc) : IDomainEvent;
