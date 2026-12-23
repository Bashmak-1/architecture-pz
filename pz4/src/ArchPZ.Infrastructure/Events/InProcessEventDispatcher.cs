using ArchPZ.Application.Events;
using ArchPZ.Domain.Common;
using Microsoft.Extensions.Logging;

namespace ArchPZ.Infrastructure.Events;

/// <summary>
/// Власний простий диспетчер подій у межах процесу (без сторонніх бібліотек).
/// Помилка одного обробника не скасовує вже виконану операцію й не заважає іншим обробникам.
/// </summary>
public sealed class InProcessEventDispatcher(IEnumerable<IEventHandler> handlers, ILogger<InProcessEventDispatcher> logger)
    : IEventDispatcher
{
    private readonly IReadOnlyList<IEventHandler> _handlers = handlers.ToList();

    public async Task DispatchAsync(IEnumerable<IDomainEvent> events, CancellationToken ct)
    {
        foreach (var domainEvent in events)
        foreach (var handler in _handlers.Where(h => h.CanHandle(domainEvent)))
        {
            try { await handler.HandleAsync(domainEvent, ct); }
            catch (Exception ex)
            {
                logger.LogError(ex, "Обробник {Handler} не зміг обробити {Event}", handler.GetType().Name, domainEvent.GetType().Name);
            }
        }
    }
}
