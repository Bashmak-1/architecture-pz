using ArchPZ.Application.Customers;

namespace ArchPZ.WebApi.Endpoints;

public static class CustomerEndpoints
{
    public static void MapCustomerEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/customers", async (RegisterCustomerCommand command, CustomerService service, CancellationToken ct) =>
        {
            var customer = await service.RegisterAsync(command, ct);
            return Results.Created($"/customers/{customer.Id}", new { id = customer.Id });
        });
    }
}
