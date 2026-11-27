using Domain.Common;
using Domain.Ticketing.Entities;
using Domain.Ticketing.Enums;
using Domain.Ticketing.Events;

namespace Domain.UnitTests.Ticketing;

public class SeatHoldTests
{
    private static readonly DateTime NowUtc = new(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);
    private static readonly TimeSpan Duration = TimeSpan.FromMinutes(10);

    private static List<Guid> CreateSeatIds(int count) =>
        Enumerable.Range(0, count).Select(_ => Guid.NewGuid()).ToList();

    private static SeatHold CreateHold(int seatCount = 2) => SeatHold.Create(
        Guid.NewGuid(),
        Guid.NewGuid(),
        CreateSeatIds(seatCount),
        NowUtc,
        Duration);

    [Fact]
    public void Create_Should_SetActiveStatus_Expiration_And_RaiseEvent()
    {
        var hold = CreateHold();

        Assert.Equal(SeatHoldStatus.Active, hold.Status);
        Assert.Equal(NowUtc.Add(Duration), hold.ExpiresAtUtc);
        Assert.Equal(2, hold.SeatIds.Count);
        Assert.Contains(hold.DomainEvents, e => e is SeatsHeldDomainEvent);
    }

    [Fact]
    public void Create_Should_DeduplicateSeatIds()
    {
        var seatId = Guid.NewGuid();

        var hold = SeatHold.Create(
            Guid.NewGuid(), Guid.NewGuid(), [seatId, seatId], NowUtc, Duration);

        Assert.Single(hold.SeatIds);
    }

    [Fact]
    public void Create_WithNoSeats_Should_Throw()
    {
        Assert.Throws<DomainException>(() => SeatHold.Create(
            Guid.NewGuid(), Guid.NewGuid(), [], NowUtc, Duration));
    }

    [Fact]
    public void Create_ExceedingMaxSeats_Should_Throw()
    {
        Assert.Throws<DomainException>(() => CreateHold(SeatHold.MaxSeatsPerHold + 1));
    }

    [Fact]
    public void Create_WithZeroDuration_Should_Throw()
    {
        Assert.Throws<DomainException>(() => SeatHold.Create(
            Guid.NewGuid(), Guid.NewGuid(), CreateSeatIds(1), NowUtc, TimeSpan.Zero));
    }

    [Fact]
    public void IsExpired_Should_CompareAgainstExpiration()
    {
        var hold = CreateHold();

        Assert.False(hold.IsExpired(NowUtc.AddMinutes(9)));
        Assert.True(hold.IsExpired(NowUtc.AddMinutes(10)));
        Assert.True(hold.IsExpired(NowUtc.AddMinutes(11)));
    }

    [Fact]
    public void Confirm_BeforeExpiration_Should_SetConfirmed_And_RaiseEvent()
    {
        var hold = CreateHold();

        hold.Confirm(NowUtc.AddMinutes(5));

        Assert.Equal(SeatHoldStatus.Confirmed, hold.Status);
        Assert.Contains(hold.DomainEvents, e => e is SeatHoldConfirmedDomainEvent);
    }

    [Fact]
    public void Confirm_AfterExpiration_Should_Expire_And_Throw()
    {
        var hold = CreateHold();

        Assert.Throws<DomainException>(() => hold.Confirm(NowUtc.AddMinutes(11)));
        Assert.Equal(SeatHoldStatus.Expired, hold.Status);
    }

    [Fact]
    public void MarkAsExpired_Should_RaiseExpiredEvent_OnlyOnce()
    {
        var hold = CreateHold();

        hold.MarkAsExpired();
        hold.MarkAsExpired();

        Assert.Equal(SeatHoldStatus.Expired, hold.Status);
        Assert.Single(hold.DomainEvents.OfType<SeatHoldExpiredDomainEvent>());
    }

    [Fact]
    public void Release_ActiveHold_Should_SetReleased()
    {
        var hold = CreateHold();

        hold.Release();

        Assert.Equal(SeatHoldStatus.Released, hold.Status);
    }

    [Fact]
    public void Release_ConfirmedHold_Should_Throw()
    {
        var hold = CreateHold();
        hold.Confirm(NowUtc.AddMinutes(1));

        Assert.Throws<DomainException>(() => hold.Release());
    }
}
