using Application.Common.Exceptions;
using Application.Interfaces;
using Application.Interfaces.Ticketing;
using Application.Ticketing.Commands.HoldSeats;
using Domain.Common;
using Domain.Ticketing.Entities;
using Domain.Ticketing.Enums;
using Domain.ValueObjects;
using NSubstitute;

namespace Application.UnitTests.Ticketing;

public class HoldSeatsCommandHandlerTests
{
    private readonly ISeatRepository _seatRepository = Substitute.For<ISeatRepository>();
    private readonly ISeatHoldRepository _seatHoldRepository = Substitute.For<ISeatHoldRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly HoldSeatsCommandHandler _handler;
    private readonly Guid _concertId = Guid.NewGuid();
    private readonly Guid _customerId = Guid.NewGuid();

    public HoldSeatsCommandHandlerTests()
    {
        _handler = new HoldSeatsCommandHandler(
            _seatRepository, _seatHoldRepository, _unitOfWork,
            TestHelpers.CreateClock(), TestHelpers.CreateMapper());
    }

    private ConcertSeat CreateSeat(Guid? concertId = null) => ConcertSeat.Create(
        concertId ?? _concertId,
        Guid.NewGuid(),
        SeatCoordinate.Create("VIP", "A", Random.Shared.Next(1, 1000)),
        Money.Create(120m));

    private void SetupSeats(params ConcertSeat[] seats)
    {
        _seatRepository.GetByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(seats.ToList());
    }

    [Fact]
    public async Task Handle_WithAvailableSeats_Should_CreateHold_And_MarkSeatsHeld()
    {
        var seats = new[] { CreateSeat(), CreateSeat() };
        SetupSeats(seats);
        var command = new HoldSeatsCommand(_concertId, _customerId, seats.Select(s => s.Id).ToList());
        SeatHold? savedHold = null;
        await _seatHoldRepository.AddAsync(Arg.Do<SeatHold>(h => savedHold = h), Arg.Any<CancellationToken>());

        var dto = await _handler.Handle(command, CancellationToken.None);

        Assert.Equal("Active", dto.Status);
        Assert.Equal(TestHelpers.NowUtc.AddMinutes(10), dto.ExpiresAtUtc);
        Assert.All(seats, s => Assert.Equal(SeatStatus.Held, s.Status));
        Assert.All(seats, s => Assert.Equal(savedHold!.Id, s.CurrentHoldId));
        _seatRepository.Received(seats.Length).Update(Arg.Any<ConcertSeat>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WithMissingSeat_Should_ThrowNotFound()
    {
        SetupSeats(CreateSeat()); // solo 1 de 2 asientos existe
        var command = new HoldSeatsCommand(_concertId, _customerId, [Guid.NewGuid(), Guid.NewGuid()]);

        await Assert.ThrowsAsync<NotFoundException>(() => _handler.Handle(command, CancellationToken.None));

        await _unitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync(default);
    }

    [Fact]
    public async Task Handle_WithSeatFromOtherConcert_Should_ThrowDomainException()
    {
        var foreignSeat = CreateSeat(concertId: Guid.NewGuid());
        SetupSeats(foreignSeat);
        var command = new HoldSeatsCommand(_concertId, _customerId, [foreignSeat.Id]);

        await Assert.ThrowsAsync<DomainException>(() => _handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_WithAlreadyHeldSeat_Should_ThrowDomainException()
    {
        var seat = CreateSeat();
        seat.Hold(Guid.NewGuid());
        SetupSeats(seat);
        var command = new HoldSeatsCommand(_concertId, _customerId, [seat.Id]);

        await Assert.ThrowsAsync<DomainException>(() => _handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public void Validator_WithTooManySeats_Should_Fail()
    {
        var validator = new HoldSeatsCommandValidator();
        var seatIds = Enumerable.Range(0, SeatHold.MaxSeatsPerHold + 1).Select(_ => Guid.NewGuid()).ToList();

        var result = validator.Validate(new HoldSeatsCommand(_concertId, _customerId, seatIds));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validator_WithEmptySeats_Should_Fail()
    {
        var validator = new HoldSeatsCommandValidator();

        var result = validator.Validate(new HoldSeatsCommand(_concertId, _customerId, []));

        Assert.False(result.IsValid);
    }
}
