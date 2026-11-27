using Domain.Ticketing.Entities;
using Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.UnitTests.Persistence;

public class ConcertSeatConcurrencyTests
{
    [Fact]
    public async Task SaveChanges_WhenTwoContextsHoldSameSeat_ThrowsDbUpdateConcurrencyException()
    {
        using var database = new SqliteTestDatabase();
        var seat = ConcertSeat.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            SeatCoordinate.Create("Platea", "A", 1),
            Money.Create(80m));

        await using (var context = database.CreateContext())
        {
            await context.ConcertSeats.AddAsync(seat);
            await context.SaveChangesAsync();
        }

        await using var first = database.CreateContext();
        await using var second = database.CreateContext();
        var seatInFirst = await first.ConcertSeats.SingleAsync(s => s.Id == seat.Id);
        var seatInSecond = await second.ConcertSeats.SingleAsync(s => s.Id == seat.Id);

        seatInFirst.Hold(Guid.NewGuid());
        await first.SaveChangesAsync();

        seatInSecond.Hold(Guid.NewGuid());

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync());
    }

    [Fact]
    public async Task SaveChanges_WhenSeatVersionIsCurrent_UpdatesStatusAndVersion()
    {
        using var database = new SqliteTestDatabase();
        var seat = ConcertSeat.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            SeatCoordinate.Create("Platea", "A", 1),
            Money.Create(80m));
        var holdId = Guid.NewGuid();

        await using (var context = database.CreateContext())
        {
            await context.ConcertSeats.AddAsync(seat);
            await context.SaveChangesAsync();
        }

        await using (var context = database.CreateContext())
        {
            var tracked = await context.ConcertSeats.SingleAsync(s => s.Id == seat.Id);
            tracked.Hold(holdId);
            await context.SaveChangesAsync();
        }

        await using var readContext = database.CreateContext();
        var loaded = await readContext.ConcertSeats.SingleAsync(s => s.Id == seat.Id);

        Assert.Equal(Domain.Ticketing.Enums.SeatStatus.Held, loaded.Status);
        Assert.Equal(holdId, loaded.CurrentHoldId);
        Assert.Equal(2, loaded.Version);
        Assert.Equal("Platea", loaded.Coordinate.SectionName);
        Assert.Equal(80m, loaded.Price.Amount);
    }
}