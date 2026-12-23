using ArchPZ.Application.Customers;
using ArchPZ.Application.Events;
using ArchPZ.Application.Orders;
using ArchPZ.Application.Orders.Discounts;
using ArchPZ.Application.Orders.EventHandlers;
using ArchPZ.Application.Persistence;
using ArchPZ.Domain.Common;
using ArchPZ.Infrastructure.Customers;
using ArchPZ.Infrastructure.Events;
using ArchPZ.Infrastructure.Notifications;
using ArchPZ.WebApi.Endpoints;
using Microsoft.EntityFrameworkCore;

// Точка складання: налаштовуємо БД, залежності та HTTP.
var builder = WebApplication.CreateBuilder(args);
var databasePath = builder.Configuration["Database:Path"]
    ?? Path.Combine(builder.Environment.ContentRootPath, "archpz.db");

builder.Services.AddDbContext<ShopDbContext>(options => options.UseSqlite($"Data Source={databasePath};Pooling=False"));
builder.Services.AddScoped<ICustomerDirectory, CustomerDirectory>();
builder.Services.AddScoped<CustomerService>();
// Залежності сервісу тепер передаються ззовні (DIP). Складання вручну тут - проміжний стан, див. pz4.
builder.Services.AddScoped(sp => new OrderApplicationService(
    sp.GetRequiredService<ShopDbContext>(),
    sp.GetRequiredService<ICustomerDirectory>(),
    new DiscountPolicy([new VolumeDiscountRule(), new LargeOrderDiscountRule()]),
    sp.GetRequiredService<IEventDispatcher>()));
builder.Services.AddScoped<OrderQueryService>();
// Події: підписки на подію збираємо в одному місці; ініціатор подій про обробники не знає.
builder.Services.AddScoped<IEventDispatcher>(sp => new InProcessEventDispatcher(
    [new OrderCreatedNotificationHandler(new EmailNotificationSender()), new OrderCreatedAuditHandler()],
    sp.GetRequiredService<ILogger<InProcessEventDispatcher>>()));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
    scope.ServiceProvider.GetRequiredService<ShopDbContext>().Database.EnsureCreated();

// Перетворюємо помилки Domain/Application на HTTP-відповіді.
app.Use(async (context, next) =>
{
    try { await next(context); }
    catch (Exception ex) when (ex is DomainRuleException or OrderNotFoundException or CustomerNotFoundException)
    {
        context.Response.StatusCode = ex is DomainRuleException ? StatusCodes.Status400BadRequest : StatusCodes.Status404NotFound;
        await context.Response.WriteAsJsonAsync(new { error = ex.Message });
    }
});

app.MapCustomerEndpoints();
app.MapOrderEndpoints();

app.Run();

// Потрібно, щоб smoke-проєкт міг підняти застосунок в пам'яті (WebApplicationFactory).
public partial class Program;
