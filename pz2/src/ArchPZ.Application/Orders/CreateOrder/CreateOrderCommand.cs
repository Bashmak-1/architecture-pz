namespace ArchPZ.Application.Orders.CreateOrder;

/// <summary>Вхідна команда створення замовлення (DTO рівня Application).</summary>
public sealed record CreateOrderCommand(Guid CustomerId, IReadOnlyList<CreateOrderItem> Items);

public sealed record CreateOrderItem(string ProductName, int Quantity, decimal UnitPrice);
