using Domain.Catalog.Entities;
using Domain.Common;
using Domain.ValueObjects;

namespace Domain.UnitTests.Catalog;

public class TicketTierTests
{
    private static TicketTier CreateTier(int capacity = 100) =>
        TicketTier.Create("General", Money.Create(75m), capacity);

    [Fact]
    public void Create_Should_StartWithFullRemainingCapacity()
    {
        var tier = CreateTier();

        Assert.Equal(100, tier.AllocatedCapacity);
        Assert.Equal(0, tier.SoldCount);
        Assert.Equal(100, tier.RemainingCapacity);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Create_WithInvalidCapacity_Should_Throw(int capacity)
    {
        Assert.Throws<DomainException>(() => CreateTier(capacity));
    }

    [Fact]
    public void HasAvailableQuota_Should_RespectRemainingCapacity()
    {
        var tier = CreateTier(10);

        Assert.True(tier.HasAvailableQuota(10));
        Assert.False(tier.HasAvailableQuota(11));
        Assert.False(tier.HasAvailableQuota(0));
    }

    [Fact]
    public void RegisterSale_Should_DecreaseRemainingCapacity()
    {
        var tier = CreateTier(10);

        tier.RegisterSale(4);

        Assert.Equal(4, tier.SoldCount);
        Assert.Equal(6, tier.RemainingCapacity);
    }

    [Fact]
    public void RegisterSale_ExceedingQuota_Should_Throw()
    {
        var tier = CreateTier(5);

        Assert.Throws<DomainException>(() => tier.RegisterSale(6));
        Assert.Equal(0, tier.SoldCount);
    }

    [Fact]
    public void RegisterSale_WithZeroQuantity_Should_Throw()
    {
        var tier = CreateTier();

        Assert.Throws<DomainException>(() => tier.RegisterSale(0));
    }
}
