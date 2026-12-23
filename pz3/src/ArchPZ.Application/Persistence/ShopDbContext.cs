using ArchPZ.Domain.Customers;
using ArchPZ.Domain.Ordering;
using Microsoft.EntityFrameworkCore;

namespace ArchPZ.Application.Persistence;

/// <summary>
/// Єдиний DbContext застосунку (одна фізична БД, логічно — дві моделі: Ordering і Customers).
/// Відомий недолік поточного етапу: контекст EF лежить у шарі Application і сервіси
/// працюють із ним напряму.
/// </summary>
public sealed class ShopDbContext(DbContextOptions<ShopDbContext> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<Customer> Customers => Set<Customer>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Order>(order =>
        {
            order.HasKey(o => o.Id);
            order.OwnsOne(o => o.Discount);
            order.OwnsMany(o => o.Items, item =>
            {
                item.WithOwner().HasForeignKey("OrderId");
                item.Property<int>("Id");
                item.HasKey("Id");
                item.OwnsOne(i => i.UnitPrice);
                item.Ignore(i => i.LineTotal);
            });
            order.Ignore(o => o.DomainEvents);
            order.Ignore(o => o.Subtotal);
            order.Ignore(o => o.Total);
        });

        modelBuilder.Entity<Customer>(customer =>
        {
            customer.HasKey(c => c.Id);
            customer.Ignore(c => c.DomainEvents);
        });
    }
}
