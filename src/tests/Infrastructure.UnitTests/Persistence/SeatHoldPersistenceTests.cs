using Domain.Ticketing.Entities;
using Infrastructure.Persistence.Repositories;

namespace Infrastructure.UnitTests.Persistence;

public class SeatHoldPersistenceTests
{
    private static readonly DateTime NowUtc = SqliteTestDatabase.NowUtc;

    [Fact]
    public async Task SaveSeatHold_WithSeatIds_RoundTripsPrimitiveCollection()
    {
        using var database = new SqliteTestDatabase();
        var seatIds = new List<Guid> { Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid() };
        var hold = SeatHold.Create(Guid.NewGuid(), Guid.NewGuid(), seatIds, NowUtc, TimeSpan.FromMinutes(10));

        await using (var context = database.CreateContext())
        {
            await context.SeatHolds.AddAsync(hold);
            await context.SaveChangesAsync();
        }

        await using var readContext = database.CreateContext();
        var loaded = await readContext.SeatHolds.FindAsync(hold.Id);

        Assert.NotNull(loaded);
        Assert.Equal(seatIds, loaded.SeatIds);
        Assert.Equal(hold.ExpiresAtUtc, loaded.ExpiresAtUtc);
    }

    [Fact]
    public async Task GetExpiredActiveAsync_WithMixedHolds_ReturnsOnlyExpiredActiveHolds()
    {
        using var database = new SqliteTestDatabase();
        var concertId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        var expired = SeatHold.Create(
            concertId, customerId, [Guid.NewGuid()], NowUtc.AddMinutes(-20), TimeSpan.FromMinutes(10));
        var active = SeatHold.Create(
            concertId, customerId, [Guid.NewGuid()], NowUtc, TimeSpan.FromMinutes(10));
        var confirmed = SeatHold.Create(
            concertId, customerId, [Guid.NewGuid()], NowUtc.AddMinutes(-30), TimeSpan.FromMinutes(10));
        confirmed.Confirm(NowUtc.AddMinutes(-25));

        await using (var context = database.CreateContext())
        {
            await context.SeatHolds.AddRangeAsync(expired, active, confirmed);
            await context.SaveChangesAsync();
        }

        await using var readContext = database.CreateContext();
        var repository = new SeatHoldRepository(readContext);

        var result = await repository.GetExpiredActiveAsync(NowUtc);

        var single = Assert.Single(result);
        Assert.Equal(expired.Id, single.Id);
    }
}