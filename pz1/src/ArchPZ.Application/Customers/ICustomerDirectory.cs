namespace ArchPZ.Application.Customers;

/// <summary>
/// Контракт між bounded context: Ordering питає Customers лише "чи існує такий клієнт"
/// і не бачить його внутрішньої моделі.
/// </summary>
public interface ICustomerDirectory
{
    Task<bool> ExistsAsync(Guid customerId, CancellationToken ct);
}
