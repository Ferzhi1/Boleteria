using Domain.Common;

namespace Domain.ValueObjects;

public sealed class Money : ValueObject
{
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = "USD";

    private Money()
    {
    }

    private Money(decimal amount, string currency)
    {
        Amount = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
        Currency = currency.Trim().ToUpperInvariant();
    }

    public static Money Create(decimal amount, string currency = "USD")
    {
        if (amount < 0)
        {
            throw new DomainException("El monto monetario no puede ser negativo.", "invalid_money_amount");
        }

        if (string.IsNullOrWhiteSpace(currency) || currency.Trim().Length != 3)
        {
            throw new DomainException("La moneda debe ser un código ISO de 3 letras (ej. USD, EUR, MXN).", "invalid_currency");
        }

        return new Money(amount, currency);
    }

    public static Money Zero(string currency = "USD") => Create(0m, currency);

    public Money Add(Money other)
    {
        EnsureSameCurrency(other);
        return Create(Amount + other.Amount, Currency);
    }

    public Money Multiply(int factor)
    {
        if (factor < 0)
        {
            throw new DomainException("El factor de multiplicación no puede ser negativo.", "invalid_money_factor");
        }

        return Create(Amount * factor, Currency);
    }

    private void EnsureSameCurrency(Money other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (!string.Equals(Currency, other.Currency, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException(
                $"No se pueden operar montos de distintas monedas ({Currency} vs {other.Currency}).",
                "currency_mismatch");
        }
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Amount;
        yield return Currency;
    }

    public override string ToString() => $"{Amount:0.00} {Currency}";
}
