namespace ArchPZ.Application.Customers;

public sealed class CustomerNotFoundException(Guid id) : Exception($"Клієнта {id} не знайдено.");
