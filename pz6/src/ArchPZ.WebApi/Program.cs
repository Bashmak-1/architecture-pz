using ArchPZ.Application.Customers;
using ArchPZ.Application.Events;
using ArchPZ.Application.Orders;
using ArchPZ.Application.Orders.Discounts;
using ArchPZ.Application.Orders.EventHandlers;
using ArchPZ.Application.Notifications;
using ArchPZ.Application.Persistence;
using ArchPZ.Domain.Common;
using ArchPZ.Infrastructure.Events;
using ArchPZ.Infrastructure.Notifications;
using ArchPZ.Infrastructure.Persistence;
using ArchPZ.WebApi.Endpoints;
using Microsoft.EntityFrameworkCore;

// Точка складання: налаштовуємо БД, залежності та HTTP.
var builder = WebApplication.CreateBuilder(args);
var databasePath = builder.Configuration["Database:Path"]
    ?? Path.Combine(builder.Environment.ContentRootPath, "archpz.db");

// Контейнер DI. Усі залежності - через конструктор; жодного new у бізнес-логіці й жодного service locator.
// Перевірка життєвих циклів під час старту: singleton не може захопити scoped-залежність.
builder.Host.UseDefaultServiceProvider(options =>
{
    options.ValidateScopes = true;
    options.ValidateOnBuild = true;
});

// Scoped: живе рівно один HTTP-запит. DbContext та все, що його використовує, ділять один екземпляр на запит.
builder.Services.AddDbContext<ShopDbContext>(options => options.UseSqlite($"Data Source={databasePath};Pooling=False"));
// Application бачить лише інтерфейси; реалізації на EF підставляються тут, у точці складання.
builder.Services.AddScoped<IOrderRepository, EfOrderRepository>();
builder.Services.AddScoped<ICustomerRepository, EfCustomerRepository>();
builder.Services.AddScoped<ICustomerDirectory, EfCustomerRepository>();
builder.Services.AddScoped<IUnitOfWork, EfUnitOfWork>();
builder.Services.AddScoped<CustomerService>();
builder.Services.AddScoped<OrderApplicationService>();
builder.Services.AddScoped<OrderQueryService>();
builder.Services.AddScoped<IEventDispatcher, InProcessEventDispatcher>();

// Singleton: без стану, безпечні для спільного використання на весь час життя застосунку.
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IDiscountRule, VolumeDiscountRule>();
builder.Services.AddSingleton<IDiscountRule, LargeOrderDiscountRule>();
builder.Services.AddSingleton<IDiscountPolicy, DiscountPolicy>();

// Transient: легкі обробники й відправник, новий екземпляр на кожне звернення до контейнера.
builder.Services.AddTransient<IOrderMapper, OrderMapper>();
builder.Services.AddTransient<INotificationSender, EmailNotificationSender>();
builder.Services.AddTransient<IEventHandler, OrderCreatedNotificationHandler>();
builder.Services.AddTransient<IEventHandler, OrderCreatedAuditHandler>();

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
