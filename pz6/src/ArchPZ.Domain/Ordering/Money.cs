using ArchPZ.Domain.Common;

namespace ArchPZ.Domain.Ordering;

/// <summary>
/// Value Object "гроші": незмінний, порівнюється за значенням, сам охороняє свої інваріанти.
/// Належить bounded context Ordering.
/// </summary>
public sealed record Money
{
    public const string DefaultCurrency = "UAH";

    public decimal Amount { get; private set; }
    public string Currency { get; private set; }

    public Money(decimal amount, string currency = DefaultCurrency)
    {
        if (amount < 0) throw new DomainRuleException("Сума не може бути від'ємною.");
        if (string.IsNullOrWhiteSpace(currency)) throw new DomainRuleException("Валюта обов'язкова.");
        Amount = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
        Currency = currency.Trim().ToUpperInvariant();
    }

    public static Money Zero => new(0);

    public Money Add(Money other) { EnsureSameCurrency(other); return new Money(Amount + other.Amount, Currency); }
    public Money Subtract(Money other) { EnsureSameCurrency(other); return new Money(Amount - other.Amount, Currency); }
    public Money Multiply(int factor) => new(Amount * factor, Currency);

    private void EnsureSameCurrency(Money other)
    {
        if (Currency != other.Currency) throw new DomainRuleException("Не можна змішувати різні валюти.");
    }
}
