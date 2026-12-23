using Microsoft.AspNetCore.Hosting;
using System.Net;
using ArchPZ.Application.Events;
using ArchPZ.Application.Caching;
using ArchPZ.Application.Customers;
using ArchPZ.Application.Orders;
using ArchPZ.Application.Orders.CreateOrder;
using FluentValidation;
using ArchPZ.Application.Orders.Dto;
using ArchPZ.Application.Persistence;
using ArchPZ.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using System.Net.Http.Json;
using System.Text.Json;
using ArchPZ.Application.Notifications;
using ArchPZ.Application.Orders.Discounts;
using ArchPZ.Application.Orders.EventHandlers;
using ArchPZ.Domain.Common;
using ArchPZ.Domain.Customers;
using ArchPZ.Domain.Ordering;
using ArchPZ.Domain.Ordering.Events;
using Microsoft.AspNetCore.Mvc.Testing;

// Smoke-перевірка етапу pz9: спочатку чиста доменна модель, потім сценарій через справжній HTTP-конвеєр.
// Явний клас замість top-level: інакше тип Program цього проєкту затьмарює Program з WebApi.
public static class Checks
{
    public static async Task<int> Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        var failures = 0;
        var stdout = Console.Out; // Check пише сюди, навіть коли Console.Out тимчасово перехоплено
        void Check(bool condition, string name)
        {
            stdout.WriteLine($"{(condition ? "PASS" : "FAIL")}: {name}");
            if (!condition) failures++;
        }
        void Reject(Action action, string name)
        {
            try { action(); }
            catch (DomainRuleException) { Check(true, name); return; }
            Check(false, name);
        }

        // --- Domain ---
        Reject(() => new Money(-1), "Money: від'ємна сума відхиляється");
        Check(new Money(10) == new Money(10.00m), "Money: рівність за значенням");
        Reject(() => Order.Create(Guid.NewGuid(), [], DateTime.UtcNow), "Order: порожнє замовлення відхиляється");
        Reject(() => new OrderItem("Книга", 0, new Money(10)), "OrderItem: кількість 0 відхиляється");
        Reject(() => new Customer("Іван", "no-at-sign"), "Customer: некоректний email відхиляється");
        var domainOrder = Order.Create(Guid.NewGuid(), [new OrderItem("Книга", 2, new Money(50))], DateTime.UtcNow);
        Check(domainOrder.Total.Amount == 100m, "Order: Total = сума позицій");
        Check(domainOrder.DomainEvents.OfType<OrderCreated>().Count() == 1, "Order.Create породжує подію OrderCreated");
        domainOrder.Cancel();
        Reject(() => domainOrder.Cancel(), "Order: повторне скасування відхиляється");

        // --- SOLID: OCP (нове правило без зміни DiscountPolicy), DIP (підміна залежностей у тесті) ---
        var big = Order.Create(Guid.NewGuid(), [new OrderItem("Сервер", 1, new Money(6000))], DateTime.UtcNow);
        var policy = new DiscountPolicy([new VolumeDiscountRule(), new LargeOrderDiscountRule()]);
        Check(policy.Calculate(big).Amount == 600m, "DiscountPolicy: 10% від 6000 (поведінка збережена)");
        Check(new DiscountPolicy([new VolumeDiscountRule(), new LargeOrderDiscountRule()]).Calculate(domainOrder).Amount == 0m, "DiscountPolicy: без знижки до 1000");
        Check(new DiscountPolicy([new FixedRule()]).Calculate(big).Amount == 42m, "OCP: нове правило підключено без зміни політики");
        var fake = new FakeSender();
        await new OrderCreatedNotificationHandler(fake).HandleAsync(new ArchPZ.Domain.Ordering.Events.OrderCreated(Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow), CancellationToken.None);
        Check(fake.Calls == 1, "DIP: обробник працює з підробним INotificationSender");

        // --- Repository + Unit of Work: Application працює лише з абстракціями ---
        Check(!typeof(OrderApplicationService).Assembly.GetReferencedAssemblies().Any(a => a.Name!.StartsWith("Microsoft.EntityFrameworkCore")),
            "Application не посилається на EF Core");
        var repo = new FakeOrderRepository();
        var uow = new FakeUnitOfWork();
        var service = new OrderApplicationService(repo, uow, new AlwaysExists(), policy, new NoEvents(), TimeProvider.System, new OrderMapper(), new FakeCache());
        var made = await service.CreateAsync(new CreateOrderCommand(Guid.NewGuid(), [new CreateOrderItem("Товар", 1, 10m)]), CancellationToken.None);
        Check(repo.Added.Any(o => o.Id == made.Id) && uow.Saves == 1, "Створення: AddAsync + рівно один SaveChanges (на фейках, без БД)");
        await service.CancelAsync(made.Id, CancellationToken.None);
        Check(repo.Added.Single().Status == OrderStatus.Cancelled && uow.Saves == 2, "Скасування: стан змінено, зміни зафіксовано через UoW");

        // --- DTO: доменні сутності не виходять за межі Application ---
        var domainTypes = new[] { typeof(OrderApplicationService), typeof(OrderQueryService), typeof(CustomerService), typeof(IOrderMapper) }
            .SelectMany(t => t.GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly))
            .Select(m => m.ReturnType.IsGenericType ? m.ReturnType.GetGenericArguments()[0] : m.ReturnType)
            .Where(t => t.Assembly == typeof(Order).Assembly).ToList();
        Check(domainTypes.Count == 0, "Публічні методи Application не повертають доменних типів");
        var mapped = new OrderMapper().ToDto(domainOrder);
        Check(mapped.Items.Count == 1 && mapped.Total == 100m && mapped.Status == "Cancelled", "OrderMapper: Order -> OrderDto");

        // --- Кеш: TTL з явними секундами, кеш-промах -> БД, інвалідація при зміні ---
        var fakeCache = new FakeCache();
        var queryRepo = new FakeOrderRepository();
        await queryRepo.AddAsync(domainOrder, CancellationToken.None);
        var query = new OrderQueryService(queryRepo, new OrderMapper(), fakeCache);
        await query.GetByIdAsync(domainOrder.Id, CancellationToken.None);
        Check(fakeCache.Store.ContainsKey(OrderCacheKeys.ById(domainOrder.Id)) && fakeCache.LastTtl == OrderQueryService.CacheTtlSeconds && OrderQueryService.CacheTtlSeconds == 60,
            "Промах кешу: дані взято з репозиторію й покладено в кеш з TTL = 60 с");
        queryRepo.Added.Clear();
        Check((await query.GetByIdAsync(domainOrder.Id, CancellationToken.None)).Id == domainOrder.Id, "Влучання в кеш: репозиторій уже не потрібен");
        var cancelService = new OrderApplicationService(queryRepo, new FakeUnitOfWork(), new AlwaysExists(), policy, new NoEvents(), TimeProvider.System, new OrderMapper(), fakeCache);
        var cacheOrder = Order.Create(Guid.NewGuid(), [new OrderItem("Х", 1, new Money(5))], DateTime.UtcNow);
        await queryRepo.AddAsync(cacheOrder, CancellationToken.None);
        await query.GetByIdAsync(cacheOrder.Id, CancellationToken.None);
        await cancelService.CancelAsync(cacheOrder.Id, CancellationToken.None);
        Check(!fakeCache.Store.ContainsKey(OrderCacheKeys.ById(cacheOrder.Id)), "Інвалідація: після скасування запис видалено з кешу");

        // --- FluentValidation: валідатор окремо від домену ---
        var validator = new CreateOrderCommandValidator(new AlwaysExists());
        var good = new CreateOrderCommand(Guid.NewGuid(), [new CreateOrderItem("Товар", 2, 10m)]);
        Check((await validator.ValidateAsync(good)).IsValid, "Валідатор: коректна команда проходить");
        Check(!(await validator.ValidateAsync(good with { Items = [] })).IsValid, "Валідатор: порожній список позицій відхиляється");
        Check(!(await validator.ValidateAsync(good with { Items = [new CreateOrderItem("", 1, 1m)] })).IsValid, "Валідатор: порожня назва відхиляється");
        Check(!(await validator.ValidateAsync(good with { Items = [new CreateOrderItem("X", 1, 600_000m), new CreateOrderItem("Y", 2, 600_000m)] })).IsValid,
            "Валідатор (семантика): сума понад 1 000 000 відхиляється");
        Check(!(await new CreateOrderCommandValidator(new NeverExists()).ValidateAsync(good)).IsValid, "Валідатор (семантика): неіснуючий клієнт відхиляється");
        Check(!(await validator.ValidateAsync(new CreateOrderCommand(Guid.NewGuid(), null!))).IsValid, "Валідатор: Items = null не призводить до винятку");

        // --- HTTP (WebApi у пам'яті, тимчасова БД) ---
        var dbFile = Path.Combine(Path.GetTempPath(), $"archpz-check-{Guid.NewGuid():N}.db");
        Environment.SetEnvironmentVariable("Database__Path", dbFile);
        try
        {
            await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b => b.UseContentRoot(WebApiRoot()));
            var client = factory.CreateClient();

        // --- DI: життєві цикли та підміна залежностей ---
        using (var scopeA = factory.Services.CreateScope())
        using (var scopeB = factory.Services.CreateScope())
        {
            var a = scopeA.ServiceProvider; var b = scopeB.ServiceProvider;
            Check(a.GetRequiredService<ShopDbContext>() == a.GetRequiredService<ShopDbContext>(), "Scoped: в межах запиту один DbContext");
            Check(a.GetRequiredService<IOrderRepository>() is EfOrderRepository && a.GetRequiredService<IUnitOfWork>() is EfUnitOfWork, "Контейнер видає EF-реалізації абстракцій");
            Check(a.GetRequiredService<ShopDbContext>() != b.GetRequiredService<ShopDbContext>(), "Scoped: між запитами різні DbContext");
            Check(a.GetRequiredService<IDiscountPolicy>() == b.GetRequiredService<IDiscountPolicy>(), "Singleton: політика знижок спільна");
            Check(a.GetRequiredService<INotificationSender>() != a.GetRequiredService<INotificationSender>(), "Transient: щоразу новий відправник");
            Check(a.GetServices<IEventHandler>().Count() == 2, "Контейнер надає обидва обробники подій");
        }
        var fixedTime = new DateTimeOffset(2030, 1, 2, 3, 4, 5, TimeSpan.Zero);
        await using var factoryWithClock = factory.WithWebHostBuilder(b =>
            b.ConfigureServices(s => s.AddSingleton<TimeProvider>(new FixedTime(fixedTime))));
        var clockClient = factoryWithClock.CreateClient();

            var customerResponse = await client.PostAsJsonAsync("/customers", new { name = "Олена", email = "olena@example.com" });
            Check(customerResponse.StatusCode == HttpStatusCode.Created, "POST /customers -> 201");
            var customerBody = await customerResponse.Content.ReadFromJsonAsync<JsonElement>();
        var customerId = customerBody.GetProperty("id").GetGuid();
        Check(customerBody.GetProperty("name").GetString() == "Олена", "POST /customers повертає CustomerDto");

            var items = new[]
            {
                new { productName = "Клавіатура", quantity = 2, unitPrice = 600m },
                new { productName = "Миша", quantity = 1, unitPrice = 100m }
            };
            var original = Console.Out;
        var captured = new StringWriter();
        Console.SetOut(captured);
        var created = await client.PostAsJsonAsync("/orders", new { customerId, items });
        Console.SetOut(original);
        var output = captured.ToString();
        Check(output.Contains("[EMAIL]"), "Обробник сповіщення відпрацював на OrderCreated");
        Check(output.Contains("[AUDIT]"), "Обробник аудиту відпрацював на OrderCreated");
            Check(created.StatusCode == HttpStatusCode.Created, "POST /orders -> 201");
            var body = await created.Content.ReadFromJsonAsync<JsonElement>();
            var orderId = body.GetProperty("id").GetGuid();
            // 1300 -> знижка 5% = 65 -> разом 1235
            Check(body.GetProperty("total").GetDecimal() == 1235m, "Знижка 5% застосована: total = 1235");
        Check(body.GetProperty("status").GetString() == "Created" && !body.TryGetProperty("items", out _), "Відповідь створення - окремий компактний OrderCreatedDto");

            var fetched = await client.GetAsync($"/orders/{orderId}");
            Check(fetched.StatusCode == HttpStatusCode.OK, "GET /orders/{id} -> 200");
        var dto = await fetched.Content.ReadFromJsonAsync<JsonElement>();
        Check(dto.GetProperty("items").GetArrayLength() == 2 && dto.GetProperty("discount").GetDecimal() == 65m, "GET повертає OrderDto з позиціями та знижкою");
        Check(!dto.TryGetProperty("domainEvents", out _) && dto.GetProperty("status").ValueKind == JsonValueKind.String, "У відповіді немає внутрішніх полів домену");
        Check((await client.GetAsync($"/orders/{Guid.NewGuid()}")).StatusCode == HttpStatusCode.NotFound, "GET невідомого -> 404");

        var clockCustomer = (await (await clockClient.PostAsJsonAsync("/customers", new { name = "Тест", email = "t@example.com" })).Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        var clockOrder = await (await clockClient.PostAsJsonAsync("/orders", new { customerId = clockCustomer, items })).Content.ReadFromJsonAsync<JsonElement>();
        Check((await (await clockClient.GetAsync($"/orders/{clockOrder.GetProperty("id").GetGuid()}")).Content.ReadFromJsonAsync<JsonElement>()).GetProperty("createdAtUtc").GetDateTime() == fixedTime.UtcDateTime, "DI: годинник підмінено (TimeProvider)");

        var invalidOut = new StringWriter();
        Console.SetOut(invalidOut);
        var unknownCustomer = await client.PostAsJsonAsync("/orders", new { customerId = Guid.NewGuid(), items });
            Check(unknownCustomer.StatusCode == HttpStatusCode.BadRequest && unknownCustomer.Content.Headers.ContentType?.MediaType == "application/problem+json",
            "Невідомий клієнт (семантична валідація) -> 400 problem+json");
        var unknownErrors = (await unknownCustomer.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Check(unknownErrors.TryGetProperty("CustomerId", out _), "Помилка прив'язана до поля CustomerId");
            var badQty = await client.PostAsJsonAsync("/orders", new { customerId, items = new[] { new { productName = "X", quantity = 0, unitPrice = 5m } } });
            Check(badQty.StatusCode == HttpStatusCode.BadRequest, "Кількість 0 -> 400");
        Check((await badQty.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").TryGetProperty("Items[0].Quantity", out _),
            "Структурована відповідь: errors[\"Items[0].Quantity\"]");
        var tooBig = await client.PostAsJsonAsync("/orders", new { customerId, items = new[] { new { productName = "X", quantity = 10, unitPrice = 150_000m } } });
        Check(tooBig.StatusCode == HttpStatusCode.BadRequest && (await tooBig.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").TryGetProperty("Total", out _),
            "Сума понад ліміт -> 400, помилка Total");
        var emptyBody = await client.PostAsJsonAsync("/orders", new { });
        Check(emptyBody.StatusCode == HttpStatusCode.BadRequest, "Порожній об'єкт -> 400, а не 500");
        var nullItem = await client.PostAsync("/orders", new StringContent($"{{\"customerId\":\"{customerId}\",\"items\":[null]}}", System.Text.Encoding.UTF8, "application/json"));
        Check(nullItem.StatusCode == HttpStatusCode.BadRequest, "null-позиція -> 400, а не 500");
        Task<HttpResponseMessage> PostRaw(HttpClient http, string json) =>
            http.PostAsync("/orders", new StringContent(json, System.Text.Encoding.UTF8, "application/json"));
        async Task<bool> IsProblem(HttpResponseMessage response, string field) =>
            response.StatusCode == HttpStatusCode.BadRequest
            && response.Content.Headers.ContentType?.MediaType == "application/problem+json"
            && (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").TryGetProperty(field, out _);
        var overflow = await PostRaw(client, $"{{\"customerId\":\"{customerId}\",\"items\":[{{\"productName\":\"A\",\"quantity\":2147483647,\"unitPrice\":79228162514264337593543950335}}]}}");
        Check(await IsProblem(overflow, "Items[0].Quantity"), "Гранично великі числа -> 400, а не 500");
        var tinyPrice = await client.PostAsJsonAsync("/orders", new { customerId, items = new[] { new { productName = "X", quantity = 1, unitPrice = 0.001m } } });
        Check(await IsProblem(tinyPrice, "Items[0].UnitPrice"), "Ціна 0.001 -> 400 ValidationProblem");
        Check(await IsProblem(await PostRaw(client, "not json"), "body"), "Не JSON -> 400 problem+json");
        Check(await IsProblem(await PostRaw(client, "{\"customerId\":\"x\"}"), "body"), "Некоректний тип поля -> 400 problem+json");
        Check(await IsProblem(await PostRaw(client, ""), "body"), "Порожнє тіло -> 400 problem+json");
        await using var production = factory.WithWebHostBuilder(b => b.UseEnvironment("Production"));
        var productionClient = production.CreateClient();
        Check(await IsProblem(await PostRaw(productionClient, "not json"), "body") && await IsProblem(await PostRaw(productionClient, ""), "body"),
            "Production: нерозібране й порожнє тіло -> 400 problem+json");
        Console.SetOut(original);
        Check(!invalidOut.ToString().Contains("[AUDIT]") && !invalidOut.ToString().Contains("[EMAIL]"), "Невалідні запити не запускають use-case (подій немає)");

        // --- Memcached (справжній сервер на 11211) ---
        var memcachedUp = MemcachedUp(11211);
        var first = await (await client.GetAsync($"/orders/{orderId}")).Content.ReadFromJsonAsync<JsonElement>(); // наповнює кеш
        Check(first.GetProperty("status").GetString() == "Created", "Перше читання (промах кешу) повертає дані з БД");
        // Змінюємо БД в обхід кешу: якщо наступне читання побачить стару версію - воно справді з кешу.
        using (var scope = factory.Services.CreateScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<IOrderRepository>();
            (await repository.GetByIdAsync(orderId, CancellationToken.None))!.Cancel();
            await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(CancellationToken.None);
        }
        if (memcachedUp)
        {
            var second = await (await client.GetAsync($"/orders/{orderId}")).Content.ReadFromJsonAsync<JsonElement>();
            Check(second.GetProperty("status").GetString() == "Created", "Memcached: друге читання віддано з кешу (застарілий стан до інвалідації)");
            using var cacheScope = factory.Services.CreateScope();
            await cacheScope.ServiceProvider.GetRequiredService<ICache>().RemoveAsync(OrderCacheKeys.ById(orderId), CancellationToken.None);
            var third = await (await client.GetAsync($"/orders/{orderId}")).Content.ReadFromJsonAsync<JsonElement>();
            Check(third.GetProperty("status").GetString() == "Cancelled", "Memcached: після видалення ключа читання знову йде в БД");
        }
        else stdout.WriteLine("SKIP: Memcached на 127.0.0.1:11211 недоступний, перевірки справжнього кешу пропущено (docker run -d -p 11211:11211 memcached:1.6-alpine)");

        // Інвалідація через сам use-case: окреме замовлення.
        var invCustomer = (await (await client.PostAsJsonAsync("/customers", new { name = "Інв", email = "i@example.com" })).Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        var invOrder = (await (await client.PostAsJsonAsync("/orders", new { customerId = invCustomer, items })).Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        await client.GetAsync($"/orders/{invOrder}"); // наповнюємо кеш
        Check((await client.PostAsync($"/orders/{invOrder}/cancel", null)).StatusCode == HttpStatusCode.NoContent, "Скасування -> 204");
        var afterCancel = await (await client.GetAsync($"/orders/{invOrder}")).Content.ReadFromJsonAsync<JsonElement>();
        Check(afterCancel.GetProperty("status").GetString() == "Cancelled", "Інвалідація кешу: після скасування GET бачить свіжий стан");

        // --- Memcached НЕДОСТУПНИЙ: читання працює з БД, без 500 ---
        Environment.SetEnvironmentVariable("Memcached__Port", "11999");
        await using var offlineFactory = new WebApplicationFactory<Program>().WithWebHostBuilder(b => b.UseContentRoot(WebApiRoot()));
        var offline = offlineFactory.CreateClient();
        Environment.SetEnvironmentVariable("Memcached__Port", null);
        var offlineOrder = await offline.GetAsync($"/orders/{orderId}");
        Check(offlineOrder.StatusCode == HttpStatusCode.OK, "Кеш недоступний: GET замовлення -> 200 з БД, а не 500");
        Check((await offline.PostAsync($"/orders/{orderId}/cancel", null)).StatusCode == HttpStatusCode.BadRequest, "Кеш недоступний: зміна даних теж працює (скасування вже скасованого -> 400, не 500)");
        }
        finally
        {
            foreach (var f in Directory.GetFiles(Path.GetTempPath(), Path.GetFileName(dbFile) + "*")) try { File.Delete(f); } catch { }
        }

        Console.WriteLine(failures == 0 ? "ALL CHECKS PASSED" : $"{failures} CHECK(S) FAILED");
        return failures == 0 ? 0 : 1;
    }

    // Папка проєкту WebApi: піднімаємося до .sln, бо дефолтна евристика Mvc.Testing очікує інший макет.
    private static bool MemcachedUp(int port)
    {
        try { using var tcp = new System.Net.Sockets.TcpClient(); return tcp.ConnectAsync("127.0.0.1", port).Wait(500); }
        catch { return false; }
    }

    private static string WebApiRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !dir.GetFiles("*.sln").Any()) dir = dir.Parent;
        return Path.Combine(dir!.FullName, "src", "ArchPZ.WebApi");
    }

    private sealed class FixedRule : IDiscountRule
    {
        public Money Calculate(Order order) => new(42);
    }

    private sealed class FakeSender : INotificationSender
    {
        public int Calls;
        public void Send(string recipient, string subject, string body) => Calls++;
    }

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class FakeOrderRepository : IOrderRepository
    {
        public List<Order> Added { get; } = [];
        public Task AddAsync(Order order, CancellationToken ct) { Added.Add(order); return Task.CompletedTask; }
        public Task<Order?> GetByIdAsync(Guid id, CancellationToken ct) => Task.FromResult(Added.FirstOrDefault(o => o.Id == id));
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public int Saves;
        public Task SaveChangesAsync(CancellationToken ct) { Saves++; return Task.CompletedTask; }
    }

    private sealed class AlwaysExists : ICustomerDirectory
    {
        public Task<bool> ExistsAsync(Guid customerId, CancellationToken ct) => Task.FromResult(true);
    }

    private sealed class NeverExists : ICustomerDirectory
    {
        public Task<bool> ExistsAsync(Guid customerId, CancellationToken ct) => Task.FromResult(false);
    }

    private sealed class FakeCache : ICache
    {
        public Dictionary<string, object> Store { get; } = [];
        public int LastTtl;
        public Task<T?> GetAsync<T>(string key, CancellationToken ct) where T : class => Task.FromResult(Store.TryGetValue(key, out var v) ? v as T : null);
        public Task SetAsync<T>(string key, T value, int ttlSeconds, CancellationToken ct) where T : class { Store[key] = value; LastTtl = ttlSeconds; return Task.CompletedTask; }
        public Task RemoveAsync(string key, CancellationToken ct) { Store.Remove(key); return Task.CompletedTask; }
    }

    private sealed class NoEvents : IEventDispatcher
    {
        public Task DispatchAsync(IEnumerable<IDomainEvent> events, CancellationToken ct) => Task.CompletedTask;
    }
}
