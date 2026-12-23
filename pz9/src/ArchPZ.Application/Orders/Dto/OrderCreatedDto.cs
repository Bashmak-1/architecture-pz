namespace ArchPZ.Application.Orders.Dto;

/// <summary>Відповідь на "створити замовлення": окремий DTO лише з тим, що потрібно клієнту після створення.</summary>
public sealed record OrderCreatedDto(Guid Id, string Status, decimal Total, string Currency);
