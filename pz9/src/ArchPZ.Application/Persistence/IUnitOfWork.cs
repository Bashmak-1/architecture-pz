namespace ArchPZ.Application.Persistence;

/// <summary>
/// Одиниця роботи: усі зміни репозиторіїв у межах бізнес-операції фіксуються разом
/// (атомарно) одним викликом SaveChangesAsync.
/// </summary>
public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken ct);
}
