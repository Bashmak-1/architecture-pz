namespace ArchPZ.Application.Orders;

/// <summary>Ключі кешу в одному місці: читання й інвалідація мають збігатися.</summary>
public static class OrderCacheKeys
{
    public static string ById(Guid id) => $"order:{id}";
}
