using ArchPZ.Application.Persistence;
using ArchPZ.Application.Orders.Dto;

namespace ArchPZ.Application.Orders;

/// <summary>Читання замовлень винесено з сервісу команд: окрема відповідальність (SRP).</summary>
public sealed class OrderQueryService(IOrderRepository orders, IOrderMapper mapper)
{
    public async Task<OrderDto> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var order = await orders.GetByIdAsync(id, ct) ?? throw new OrderNotFoundException(id);
        return mapper.ToDto(order);
    }
}
