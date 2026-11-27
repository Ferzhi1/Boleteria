using Domain.Common;
using Domain.ValueObjects;

namespace Domain.UnitTests.ValueObjects;

public class MoneyTests
{
    [Fact]
    public void Create_Should_RoundToTwoDecimals()
    {
        var money = Money.Create(10.567m);

        Assert.Equal(10.57m, money.Amount);
        Assert.Equal("USD", money.Currency);
    }

    [Fact]
    public void Create_Should_NormalizeCurrencyToUpperCase()
    {
        var money = Money.Create(100m, "mxn");

        Assert.Equal("MXN", money.Currency);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-0.01)]
    public void Create_WithNegativeAmount_Should_Throw(decimal amount)
    {
        Assert.Throws<DomainException>(() => Money.Create(amount));
    }

    [Theory]
    [InlineData("")]
    [InlineData("US")]
    [InlineData("USDD")]
    [InlineData("  ")]
    public void Create_WithInvalidCurrency_Should_Throw(string currency)
    {
        Assert.Throws<DomainException>(() => Money.Create(10m, currency));
    }

    [Fact]
    public void Add_WithSameCurrency_Should_SumAmounts()
    {
        var total = Money.Create(10m).Add(Money.Create(5.5m));

        Assert.Equal(15.5m, total.Amount);
    }

    [Fact]
    public void Add_WithDifferentCurrency_Should_Throw()
    {
        var usd = Money.Create(10m, "USD");
        var eur = Money.Create(10m, "EUR");

        Assert.Throws<DomainException>(() => usd.Add(eur));
    }

    [Fact]
    public void Multiply_Should_ScaleAmount()
    {
        var total = Money.Create(25.50m).Multiply(4);

        Assert.Equal(102m, total.Amount);
    }

    [Fact]
    public void Multiply_WithNegativeFactor_Should_Throw()
    {
        Assert.Throws<DomainException>(() => Money.Create(10m).Multiply(-1));
    }

    [Fact]
    public void EqualValueObjects_Should_BeEqual()
    {
        var first = Money.Create(50m, "USD");
        var second = Money.Create(50m, "USD");

        Assert.Equal(first, second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
    }

    [Fact]
    public void DifferentValueObjects_Should_NotBeEqual()
    {
        Assert.NotEqual(Money.Create(50m), Money.Create(51m));
    }

    [Fact]
    public void Zero_Should_CreateZeroAmount()
    {
        var zero = Money.Zero("EUR");

        Assert.Equal(0m, zero.Amount);
        Assert.Equal("EUR", zero.Currency);
    }
}
