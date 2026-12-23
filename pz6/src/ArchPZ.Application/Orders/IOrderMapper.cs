using ArchPZ.Application.Orders.Dto;
using ArchPZ.Domain.Ordering;

namespace ArchPZ.Application.Orders;

/// <summary>Перетворення доменної моделі на DTO. Мапінг лише в цьому прикладному компоненті.</summary>
public interface IOrderMapper
{
    OrderDto ToDto(Order order);
    OrderCreatedDto ToCreatedDto(Order order);
}
