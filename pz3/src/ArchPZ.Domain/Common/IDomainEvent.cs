namespace ArchPZ.Domain.Common;

/// <summary>Маркер події предметної області: факт, що вже відбувся. Подія не містить логіки.</summary>
public interface IDomainEvent
{
    DateTime OccurredAtUtc { get; }
}
