using Domain.Catalog.Entities;
using Domain.Common;
using Domain.ValueObjects;

namespace Domain.UnitTests.Common;

public class AggregateRootTests
{
    private static readonly DateTime NowUtc = new(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime FutureDateUtc = NowUtc.AddMonths(3);

    private static Concert CreateConcert() => Concert.Create(
        "Rock Fest",
        "The Band",
        "Descripción",
        FutureDateUtc,
        Guid.NewGuid(),
        NowUtc);

    [Fact]
    public void Create_Should_RaiseDomainEvent()
    {
        var concert = CreateConcert();

        Assert.Single(concert.DomainEvents);
        Assert.Equal("ConcertCreatedDomainEvent", concert.DomainEvents.First().GetType().Name);
    }

    [Fact]
    public void DomainEvents_Should_HaveIdsAndTimestamps()
    {
        var concert = CreateConcert();
        var domainEvent = concert.DomainEvents.First();

        Assert.NotEqual(Guid.Empty, domainEvent.EventId);
        Assert.True(domainEvent.OccurredOnUtc <= DateTime.UtcNow);
    }

    [Fact]
    public void ClearDomainEvents_Should_EmptyCollection()
    {
        var concert = CreateConcert();

        concert.ClearDomainEvents();

        Assert.Empty(concert.DomainEvents);
    }

    [Fact]
    public void Entities_WithSameId_Should_BeEqual()
    {
        var concert = CreateConcert();
        var sameReference = concert;

        Assert.Equal(concert, sameReference);
        Assert.True(concert == sameReference);
    }

    [Fact]
    public void Entities_WithDifferentIds_Should_NotBeEqual()
    {
        var first = CreateConcert();
        var second = CreateConcert();

        Assert.NotEqual(first, second);
        Assert.True(first != second);
    }

    [Fact]
    public void DomainException_Should_CarryCode()
    {
        var exception = new DomainException("mensaje", "custom_code");

        Assert.Equal("custom_code", exception.Code);
        Assert.Equal("mensaje", exception.Message);
    }
}
