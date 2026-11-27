using Application.Interfaces;
using Application.Interfaces.Ticketing;
using Application.Ticketing.Commands.ReleaseExpiredHolds;
using Domain.Ticketing.Entities;
using Domain.Ticketing.Enums;
using Domain.ValueObjects;
using NSubstitute;

namespace Application.UnitTests.Ticketing;

public class ReleaseExpiredHoldsCommandHandlerTests
{
    private readonly ISeatHoldRepository _seatHoldRepository = Substitute.For<ISeatHoldRepository>();
    private readonly ISeatRepository _seatRepository = Substitute.For<ISeatRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly ReleaseExpiredHoldsCommandHandler _handler;

    public ReleaseExpiredHoldsCommandHandlerTests()
    {
        _handler = new ReleaseExpiredHoldsCommandHandler(
            _seatHoldRepository, _seatRepository, _unitOfWork, TestHelpers.CreateClock());
    }

    private static (SeatHold Hold, ConcertSeat Seat) CreateExpiredHoldWithSeat()
    {
        var createdAt = TestHelpers.NowUtc.AddMinutes(-15);
        var seat = ConcertSeat.Create(
            Guid.NewGuid(), Guid.NewGuid(), SeatCoordinate.Create("General", "B", 3), Money.Create(40m));
        var hold = SeatHold.Create(
            seat.ConcertId, Guid.NewGuid(), [seat.Id], createdAt, TimeSpan.FromMinutes(10));
        seat.Hold(hold.Id);
        return (hold, seat);
    }

    [Fact]
    public async Task Handle_WithExpiredHolds_Should_ExpireHolds_And_ReleaseSeats()
    {
        var (hold, seat) = CreateExpiredHoldWithSeat();
        _seatHoldRepository.GetExpiredActiveAsync(TestHelpers.NowUtc, Arg.Any<CancellationToken>())
            .Returns(new List<SeatHold> { hold });
        _seatRepository.GetByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(new List<ConcertSeat> { seat });

        var count = await _handler.Handle(new ReleaseExpiredHoldsCommand(), CancellationToken.None);

        Assert.Equal(1, count);
        Assert.Equal(SeatHoldStatus.Expired, hold.Status);
        Assert.Equal(SeatStatus.Available, seat.Status);
        Assert.Null(seat.CurrentHoldId);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WithNoExpiredHolds_Should_NotSave()
    {
        _seatHoldRepository.GetExpiredActiveAsync(TestHelpers.NowUtc, Arg.Any<CancellationToken>())
            .Returns(new List<SeatHold>());

        var count = await _handler.Handle(new ReleaseExpiredHoldsCommand(), CancellationToken.None);

        Assert.Equal(0, count);
        await _unitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync(default);
    }

    [Fact]
    public async Task Handle_Should_NotReleaseSeats_HeldByAnotherHold()
    {
        var (hold, seat) = CreateExpiredHoldWithSeat();
        // El asiento fue liberado y vuelto a bloquear por otra reserva más reciente.
        seat.ReleaseHold();
        var newerHoldId = Guid.NewGuid();
        seat.Hold(newerHoldId);

        _seatHoldRepository.GetExpiredActiveAsync(TestHelpers.NowUtc, Arg.Any<CancellationToken>())
            .Returns(new List<SeatHold> { hold });
        _seatRepository.GetByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(new List<ConcertSeat> { seat });

        await _handler.Handle(new ReleaseExpiredHoldsCommand(), CancellationToken.None);

        Assert.Equal(SeatStatus.Held, seat.Status);
        Assert.Equal(newerHoldId, seat.CurrentHoldId);
    }
}
