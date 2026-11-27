using Domain.Common;
using Domain.Ticketing.Entities;
using Domain.Ticketing.Enums;
using Domain.ValueObjects;

namespace Domain.UnitTests.Ticketing;

public class ConcertSeatTests
{
    private static ConcertSeat CreateSeat() => ConcertSeat.Create(
        Guid.NewGuid(),
        Guid.NewGuid(),
        SeatCoordinate.Create("VIP", "A", 1),
        Money.Create(120m));

    [Fact]
    public void Create_Should_StartAvailable_WithVersionOne()
    {
        var seat = CreateSeat();

        Assert.Equal(SeatStatus.Available, seat.Status);
        Assert.Null(seat.CurrentHoldId);
        Assert.Equal(1, seat.Version);
    }

    [Fact]
    public void Hold_Should_MarkHeld_And_IncrementVersion()
    {
        var seat = CreateSeat();
        var holdId = Guid.NewGuid();

        seat.Hold(holdId);

        Assert.Equal(SeatStatus.Held, seat.Status);
        Assert.Equal(holdId, seat.CurrentHoldId);
        Assert.Equal(2, seat.Version);
    }

    [Fact]
    public void Hold_WhenAlreadyHeld_Should_Throw()
    {
        var seat = CreateSeat();
        seat.Hold(Guid.NewGuid());

        Assert.Throws<DomainException>(() => seat.Hold(Guid.NewGuid()));
    }

    [Fact]
    public void Hold_WithEmptyHoldId_Should_Throw()
    {
        var seat = CreateSeat();

        Assert.Throws<DomainException>(() => seat.Hold(Guid.Empty));
    }

    [Fact]
    public void ConfirmSale_WithMatchingHold_Should_MarkSold()
    {
        var seat = CreateSeat();
        var holdId = Guid.NewGuid();
        seat.Hold(holdId);

        seat.ConfirmSale(holdId);

        Assert.Equal(SeatStatus.Sold, seat.Status);
    }

    [Fact]
    public void ConfirmSale_WithDifferentHold_Should_Throw()
    {
        var seat = CreateSeat();
        seat.Hold(Guid.NewGuid());

        Assert.Throws<DomainException>(() => seat.ConfirmSale(Guid.NewGuid()));
    }

    [Fact]
    public void ConfirmSale_WithoutHold_Should_Throw()
    {
        var seat = CreateSeat();

        Assert.Throws<DomainException>(() => seat.ConfirmSale(Guid.NewGuid()));
    }

    [Fact]
    public void ReleaseHold_Should_ReturnToAvailable_And_ClearHoldId()
    {
        var seat = CreateSeat();
        seat.Hold(Guid.NewGuid());

        seat.ReleaseHold();

        Assert.Equal(SeatStatus.Available, seat.Status);
        Assert.Null(seat.CurrentHoldId);
    }

    [Fact]
    public void ReleaseHold_WhenAvailable_Should_Throw()
    {
        var seat = CreateSeat();

        Assert.Throws<DomainException>(() => seat.ReleaseHold());
    }

    [Fact]
    public void Hold_AfterSale_Should_Throw()
    {
        var seat = CreateSeat();
        var holdId = Guid.NewGuid();
        seat.Hold(holdId);
        seat.ConfirmSale(holdId);

        Assert.Throws<DomainException>(() => seat.Hold(Guid.NewGuid()));
    }
}
