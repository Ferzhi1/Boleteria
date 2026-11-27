using Application.Catalog.Commands.CreateConcert;
using FluentValidation.TestHelper;

namespace Application.UnitTests.Catalog;

public class CreateConcertCommandValidatorTests
{
    private readonly CreateConcertCommandValidator _validator = new();

    private static CreateConcertCommand ValidCommand() => new(
        "Rock Fest", "The Band", "", TestHelpers.NowUtc.AddMonths(1), Guid.NewGuid(),
        [new CreateConcertTierRequest("General", 50m, "USD", 100)]);

    [Fact]
    public void ValidCommand_Should_Pass()
    {
        var result = _validator.TestValidate(ValidCommand());

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void EmptyTitle_Should_Fail()
    {
        _validator.TestValidate(ValidCommand() with { Title = "" })
            .ShouldHaveValidationErrorFor(x => x.Title);
    }

    [Fact]
    public void EmptyTiers_Should_Fail()
    {
        _validator.TestValidate(ValidCommand() with { Tiers = [] })
            .ShouldHaveValidationErrorFor(x => x.Tiers);
    }

    [Fact]
    public void TierWithNegativePrice_Should_Fail()
    {
        var command = ValidCommand() with
        {
            Tiers = [new CreateConcertTierRequest("General", -1m, "USD", 100)]
        };

        var result = _validator.TestValidate(command);

        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData("US")]
    [InlineData("USDD")]
    public void TierWithInvalidCurrencyLength_Should_Fail(string currency)
    {
        var command = ValidCommand() with
        {
            Tiers = [new CreateConcertTierRequest("General", 50m, currency, 100)]
        };

        Assert.False(_validator.TestValidate(command).IsValid);
    }

    [Fact]
    public void TierWithZeroCapacity_Should_Fail()
    {
        var command = ValidCommand() with
        {
            Tiers = [new CreateConcertTierRequest("General", 50m, "USD", 0)]
        };

        Assert.False(_validator.TestValidate(command).IsValid);
    }
}
