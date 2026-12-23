namespace ArchPZ.Application.Customers;

/// <summary>Відповідь на "зареєструвати клієнта".</summary>
public sealed record CustomerDto(Guid Id, string Name, string Email);
