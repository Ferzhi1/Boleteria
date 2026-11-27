using Domain.Catalog.Entities;
using Domain.Catalog.Enums;
using Domain.Catalog.Events;
using Domain.Common;
using Domain.ValueObjects;

namespace Domain.UnitTests.Catalog;

public class ConcertTests
{
    private static readonly DateTime NowUtc = new(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime EventDateUtc = NowUtc.AddMonths(2);

    private static Concert CreateDraftConcert() => Concert.Create(
        "Symphony Night",
        "City Orchestra",
        "Concierto sinfónico",
        EventDateUtc,
        Guid.NewGuid(),
        NowUtc);

    private static Concert CreatePublishedConcert()
    {
        var concert = CreateDraftConcert();
        concert.AddTicketTier("General", Money.Create(50m), 100);
        concert.Publish();
        return concert;
    }

    [Fact]
    public void Create_Should_StartAsDraft_And_RaiseCreatedEvent()
    {
        var concert = CreateDraftConcert();

        Assert.Equal(ConcertStatus.Draft, concert.Status);
        Assert.Contains(concert.DomainEvents, e => e is ConcertCreatedDomainEvent);
        Assert.NotEqual(Guid.Empty, concert.Id);
    }

    [Fact]
    public void Create_WithPastDate_Should_Throw()
    {
        Assert.Throws<DomainException>(() => Concert.Create(
            "Old Show", "Artist", "", NowUtc.AddDays(-1), Guid.NewGuid(), NowUtc));
    }

    [Theory]
    [InlineData("", "Artist")]
    [InlineData("Title", "")]
    public void Create_WithMissingRequiredData_Should_Throw(string title, string artist)
    {
        Assert.Throws<DomainException>(() => Concert.Create(
            title, artist, "", EventDateUtc, Guid.NewGuid(), NowUtc));
    }

    [Fact]
    public void Create_WithEmptyVenueId_Should_Throw()
    {
        Assert.Throws<DomainException>(() => Concert.Create(
            "Title", "Artist", "", EventDateUtc, Guid.Empty, NowUtc));
    }

    [Fact]
    public void AddTicketTier_Should_RegisterTier()
    {
        var concert = CreateDraftConcert();

        var tier = concert.AddTicketTier("VIP", Money.Create(150m), 20);

        Assert.Single(concert.TicketTiers);
        Assert.Equal("VIP", tier.Name);
        Assert.Equal(20, tier.RemainingCapacity);
    }

    [Fact]
    public void AddTicketTier_WithDuplicateName_Should_Throw()
    {
        var concert = CreateDraftConcert();
        concert.AddTicketTier("VIP", Money.Create(150m), 20);

        Assert.Throws<DomainException>(() => concert.AddTicketTier("vip", Money.Create(100m), 10));
    }

    [Fact]
    public void Publish_WithoutTiers_Should_Throw()
    {
        var concert = CreateDraftConcert();

        Assert.Throws<DomainException>(() => concert.Publish());
    }

    [Fact]
    public void Publish_WithTiers_Should_ChangeStatus_And_RaiseEvent()
    {
        var concert = CreatePublishedConcert();

        Assert.Equal(ConcertStatus.Published, concert.Status);
        Assert.Contains(concert.DomainEvents, e => e is ConcertPublishedDomainEvent);
    }

    [Fact]
    public void Publish_Twice_Should_Throw()
    {
        var concert = CreatePublishedConcert();

        Assert.Throws<DomainException>(() => concert.Publish());
    }

    [Fact]
    public void OpenSales_FromPublished_Should_SetOnSale()
    {
        var concert = CreatePublishedConcert();

        concert.OpenSales();

        Assert.Equal(ConcertStatus.OnSale, concert.Status);
    }

    [Fact]
    public void OpenSales_FromDraft_Should_Throw()
    {
        var concert = CreateDraftConcert();

        Assert.Throws<DomainException>(() => concert.OpenSales());
    }

    [Fact]
    public void MarkAsSoldOut_FromOnSale_Should_SetSoldOut()
    {
        var concert = CreatePublishedConcert();
        concert.OpenSales();

        concert.MarkAsSoldOut();

        Assert.Equal(ConcertStatus.SoldOut, concert.Status);
    }

    [Fact]
    public void Cancel_Should_SetReason_And_RaiseEvent()
    {
        var concert = CreatePublishedConcert();

        concert.Cancel("Artista enfermo");

        Assert.Equal(ConcertStatus.Cancelled, concert.Status);
        Assert.Equal("Artista enfermo", concert.CancellationReason);
        Assert.Contains(concert.DomainEvents, e => e is ConcertCancelledDomainEvent);
    }

    [Fact]
    public void Cancel_WithoutReason_Should_Throw()
    {
        var concert = CreatePublishedConcert();

        Assert.Throws<DomainException>(() => concert.Cancel("  "));
    }

    [Fact]
    public void Cancel_Twice_Should_Throw()
    {
        var concert = CreatePublishedConcert();
        concert.Cancel("Motivo");

        Assert.Throws<DomainException>(() => concert.Cancel("Otro motivo"));
    }

    [Fact]
    public void AddTicketTier_AfterCancellation_Should_Throw()
    {
        var concert = CreatePublishedConcert();
        concert.Cancel("Motivo");

        Assert.Throws<DomainException>(() => concert.AddTicketTier("Nueva", Money.Create(10m), 5));
    }
}
