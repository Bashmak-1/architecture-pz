using ArchPZ.Domain.Common;

namespace ArchPZ.Application.Events;

/// <summary>
/// Публікація подій. Ініціатор (use-case) знає лише цей інтерфейс і нічого не знає про те,
/// хто і скільки обробників на подію підписано.
/// </summary>
public interface IEventDispatcher
{
    Task DispatchAsync(IEnumerable<IDomainEvent> events, CancellationToken ct);
}
