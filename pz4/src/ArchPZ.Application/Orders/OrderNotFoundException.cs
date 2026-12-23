namespace ArchPZ.Application.Orders;

public sealed class OrderNotFoundException(Guid id) : Exception($"Замовлення {id} не знайдено.");
