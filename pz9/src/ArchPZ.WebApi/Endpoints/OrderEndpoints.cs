using ArchPZ.Application.Orders;
using ArchPZ.Application.Orders.CreateOrder;
using ArchPZ.WebApi.Validation;

namespace ArchPZ.WebApi.Endpoints;

/// <summary>Тонкий HTTP-адаптер: розпаковує запит, викликає use-case, повертає відповідь. Жодної бізнес-логіки.</summary>
public static class OrderEndpoints
{
    public static void MapOrderEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/orders");

        group.MapPost("/", async (CreateOrderCommand command, OrderApplicationService service, CancellationToken ct) =>
        {
            var created = await service.CreateAsync(command, ct);
            return Results.Created($"/orders/{created.Id}", created);
        }).AddEndpointFilter<ValidationFilter<CreateOrderCommand>>();

        group.MapGet("/{id:guid}", async (Guid id, OrderQueryService query, CancellationToken ct) =>
            Results.Ok(await query.GetByIdAsync(id, ct)));

        group.MapPost("/{id:guid}/cancel", async (Guid id, OrderApplicationService service, CancellationToken ct) =>
        {
            await service.CancelAsync(id, ct);
            return Results.NoContent();
        });
    }
}
