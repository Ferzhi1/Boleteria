using Domain.Catalog.Entities;
using Domain.Catalog.Enums;
using Domain.ValueObjects;
using Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.UnitTests.Persistence;

public class ConcertPersistenceTests
{
    private static readonly DateTime NowUtc = SqliteTestDatabase.NowUtc;

    [Fact]
    public async Task SaveConcert_WithTicketTiers_RoundTripsAggregateAndOwnedMoney()
    {
        using var database = new SqliteTestDatabase();
        var concert = Concert.Create(
            "Rock Fest", "The Band", "Gira mundial", NowUtc.AddDays(30), Guid.NewGuid(), NowUtc);
        concert.AddTicketTier("General", Money.Create(50m), 100);
        concert.AddTicketTier("VIP", Money.Create(150m, "MXN"), 20);
        concert.Publish();

        await using (var context = database.CreateContext())
        {
            await context.Concerts.AddAsync(concert);
            await context.SaveChangesAsync();
        }

        await using var readContext = database.CreateContext();
        var loaded = await readContext.Concerts
            .Include(c => c.TicketTiers)
            .FirstAsync(c => c.Id == concert.Id);

        Assert.Equal("Rock Fest", loaded.Title);
        Assert.Equal(ConcertStatus.Published, loaded.Status);
        Assert.Equal(2, loaded.TicketTiers.Count);

        var vip = loaded.TicketTiers.Single(t => t.Name == "VIP");
        Assert.Equal(150m, vip.Price.Amount);
        Assert.Equal("MXN", vip.Price.Currency);
        Assert.Equal(20, vip.AllocatedCapacity);
        Assert.Equal(0, vip.SoldCount);
    }

    [Fact]
    public async Task SaveVenue_WithSections_RoundTripsAddressAndBackingFieldCollection()
    {
        using var database = new SqliteTestDatabase();
        var venue = Venue.Create(
            "Arena Central",
            VenueAddress.Create("Av. Principal 123", "Ciudad de México", "México", "01000"));
        venue.AddSection("Platea", 10, 20);
        venue.AddSection("Balcón", 5, 15);

        await using (var context = database.CreateContext())
        {
            await context.Venues.AddAsync(venue);
            await context.SaveChangesAsync();
        }

        await using var readContext = database.CreateContext();
        var loaded = await readContext.Venues
            .Include(v => v.Sections)
            .FirstAsync(v => v.Id == venue.Id);

        Assert.Equal("Arena Central", loaded.Name);
        Assert.Equal("Ciudad de México", loaded.Address.City);
        Assert.Equal("01000", loaded.Address.PostalCode);
        Assert.Equal(2, loaded.Sections.Count);
        Assert.Equal(275, loaded.TotalCapacity);
    }

    [Fact]
    public async Task GetUpcomingAsync_WithMixedConcerts_ReturnsOnlyFutureVisibleConcertsOrderedByDate()
    {
        using var database = new SqliteTestDatabase();
        var venueId = Guid.NewGuid();

        var later = Concert.Create("Later", "A", "", NowUtc.AddDays(60), venueId, NowUtc);
        later.AddTicketTier("General", Money.Create(10m), 10);
        later.Publish();

        var sooner = Concert.Create("Sooner", "B", "", NowUtc.AddDays(10), venueId, NowUtc);
        sooner.AddTicketTier("General", Money.Create(10m), 10);
        sooner.Publish();
        sooner.OpenSales();

        var draft = Concert.Create("Draft", "C", "", NowUtc.AddDays(20), venueId, NowUtc);

        var past = Concert.Create("Past", "D", "", NowUtc.AddDays(-10), venueId, NowUtc.AddDays(-40));
        past.AddTicketTier("General", Money.Create(10m), 10);
        past.Publish();

        await using (var context = database.CreateContext())
        {
            await context.Concerts.AddRangeAsync(later, sooner, draft, past);
            await context.SaveChangesAsync();
        }

        await using var readContext = database.CreateContext();
        var repository = new ConcertRepository(readContext);

        var upcoming = await repository.GetUpcomingAsync(NowUtc);

        Assert.Equal(2, upcoming.Count);
        Assert.Equal(sooner.Id, upcoming[0].Id);
        Assert.Equal(later.Id, upcoming[1].Id);
        Assert.All(upcoming, c => Assert.NotEmpty(c.TicketTiers));
    }
}