using ArchPZ.Application.Customers;
using FluentValidation;

namespace ArchPZ.Application.Orders.CreateOrder;

/// <summary>
/// Правила перевірки вхідної команди. Виконуються до use-case, окремо від доменних інваріантів
/// (які Domain все одно охороняє сам): тут - формат і правила, зручні для користувача API.
/// </summary>
public sealed class CreateOrderCommandValidator : AbstractValidator<CreateOrderCommand>
{
    public const decimal MaxTotal = 1_000_000m;

    public CreateOrderCommandValidator(ICustomerDirectory customers)
    {
        // Синтаксичні правила: формат, порожні значення, діапазони.
        RuleFor(x => x.CustomerId)
            .NotEmpty().WithMessage("CustomerId є обов'язковим");

        RuleFor(x => x.Items)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Замовлення має містити хоча б одну позицію")
            .Must(items => items.Count <= 100).WithMessage("Позицій у замовленні не може бути більше 100");

        RuleForEach(x => x.Items).NotNull().WithMessage("Позиція не може бути порожньою")
            .ChildRules(item =>
            {
                item.RuleFor(i => i.ProductName)
                    .NotEmpty().WithMessage("Назва товару є обов'язковою")
                    .MaximumLength(100).WithMessage("Назва товару має містити не більше 100 символів");
                item.RuleFor(i => i.Quantity)
                    .InclusiveBetween(1, 1000).WithMessage("Кількість має бути від 1 до 1000");
                item.RuleFor(i => i.UnitPrice)
                    .Cascade(CascadeMode.Stop)
                    .GreaterThan(0).WithMessage("Ціна має бути додатною")
                    .LessThanOrEqualTo(MaxTotal).WithMessage("Ціна занадто велика")
                    .Must(price => price >= 0.01m && decimal.Round(price, 2) == price)
                    .WithMessage("Ціна має бути не меншою за 0,01 і мати не більше двох знаків після коми");
            });

        // Семантичні правила: потребують даних (клієнт існує) та обчислень над командою (загальна сума).
        RuleFor(x => x.CustomerId)
            .MustAsync((id, ct) => customers.ExistsAsync(id, ct))
            .WithMessage("Клієнта з таким CustomerId не знайдено")
            .When(x => x.CustomerId != Guid.Empty);

        RuleFor(x => x)
            .Must(x => x.Items.Where(i => i is not null).Sum(i => (decimal)i.Quantity * i.UnitPrice) <= MaxTotal)
            .OverridePropertyName("Total")
            .WithMessage($"Загальна сума замовлення не може перевищувати {MaxTotal:N0}")
            // Суму рахуємо лише для позицій у дозволених межах, інакше множення може переповнити decimal.
            .When(x => x.Items is { Count: > 0 and <= 100 }
                && x.Items.All(i => i is { Quantity: >= 1 and <= 1000, UnitPrice: > 0 and <= MaxTotal }));
    }
}
