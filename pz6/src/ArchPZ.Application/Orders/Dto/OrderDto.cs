namespace ArchPZ.Application.Orders.Dto;

/// <summary>Відповідь на "отримати замовлення". Лише дані, жодної логіки; доменні типи назовні не виходять.</summary>
public sealed record OrderDto(
    Guid Id,
    Guid CustomerId,
    string Status,
    DateTime CreatedAtUtc,
    IReadOnlyList<OrderItemDto> Items,
    decimal Subtotal,
    decimal Discount,
    decimal Total,
    string Currency);

public sealed record OrderItemDto(string ProductName, int Quantity, decimal UnitPrice, decimal LineTotal);
