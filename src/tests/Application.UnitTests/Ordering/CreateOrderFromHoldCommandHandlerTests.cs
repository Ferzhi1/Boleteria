using Application.Common.Exceptions;
using Application.Interfaces;
using Application.Interfaces.Ordering;
using Application.Interfaces.Ticketing;
using Application.Ordering.Commands.CreateOrderFromHold;
using Domain.Common;
using Domain.Ordering.Entities;
using Domain.Ticketing.Entities;
using Domain.ValueObjects;
using NSubstitute;

namespace Application.UnitTests.Ordering;

public class CreateOrderFromHoldCommandHandlerTests
{
    private readonly ISeatHoldRepository _seatHoldRepository = Substitute.For<ISeatHoldRepository>();
    private readonly ISeatRepository _seatRepository = Substitute.For<ISeatRepository>();
    private readonly IOrderRepository _orderRepository = Substitute.For<IOrderRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly CreateOrderFromHoldCommandHandler _handler;
    private readonly Guid _customerId = Guid.NewGuid();

    public CreateOrderFromHoldCommandHandlerTests()
    {
        _handler = new CreateOrderFromHoldCommandHandler(
            _seatHoldRepository, _seatRepository, _orderRepository, _unitOfWork,
            TestHelpers.CreateClock(), TestHelpers.CreateMapper());
    }

    private (SeatHold Hold, List<ConcertSeat> Seats) CreateActiveHoldWithSeats(int seatCount = 2)
    {
        var concertId = Guid.NewGuid();
        var seats = Enumerable.Range(0, seatCount)
            .Select(i => ConcertSeat.Create(
                concertId, Guid.NewGuid(), SeatCoordinate.Create("Platea", "A", i + 1), Money.Create(80m)))
            .ToList();
        var hold = SeatHold.Create(
            concertId, _customerId, seats.Select(s => s.Id).ToList(),
            TestHelpers.NowUtc.AddMinutes(-2), TimeSpan.FromMinutes(10));
        seats.ForEach(s => s.Hold(hold.Id));
        return (hold, seats);
    }

    private void Setup(SeatHold? hold, List<ConcertSeat>? seats = null)
    {
        _seatHoldRepository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(hold);
        if (hold is not null)
        {
            _seatRepository.GetByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>())
                .Returns(seats ?? []);
        }
    }

    [Fact]
    public async Task Handle_WithActiveHold_Should_CreateOrder_WithCorrectTotal()
    {
        var (hold, seats) = CreateActiveHoldWithSeats(2);
        Setup(hold, seats);
        Order? savedOrder = null;
        await _orderRepository.AddAsync(Arg.Do<Order>(o => savedOrder = o), Arg.Any<CancellationToken>());

        var dto = await _handler.Handle(new CreateOrderFromHoldCommand(hold.Id), CancellationToken.None);

        Assert.Equal("PendingPayment", dto.Status);
        Assert.Equal(160m, dto.TotalAmount);
        Assert.Equal(2, dto.Items.Count);
        Assert.Equal(hold.Id, savedOrder!.SeatHoldId);
        Assert.Equal(_customerId, savedOrder.CustomerId);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WithUnknownHold_Should_ThrowNotFound()
    {
        Setup(null);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            _handler.Handle(new CreateOrderFromHoldCommand(Guid.NewGuid()), CancellationToken.None));
    }

    [Fact]
    public async Task Handle_WithExpiredHold_Should_ThrowDomainException()
    {
        var (hold, seats) = CreateActiveHoldWithSeats();
        // Reloj avanzado más allá de la expiración del hold.
        var lateHandler = new CreateOrderFromHoldCommandHandler(
            _seatHoldRepository, _seatRepository, _orderRepository, _unitOfWork,
            TestHelpers.CreateClock(TestHelpers.NowUtc.AddMinutes(30)), TestHelpers.CreateMapper());
        Setup(hold, seats);

        await Assert.ThrowsAsync<DomainException>(() =>
            lateHandler.Handle(new CreateOrderFromHoldCommand(hold.Id), CancellationToken.None));

        await _unitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync(default);
    }

    [Fact]
    public async Task Handle_WhenSeatsNoLongerHeldForThisHold_Should_ThrowDomainException()
    {
        var (hold, seats) = CreateActiveHoldWithSeats();
        seats[0].ReleaseHold(); // el asiento ya no está bloqueado por este hold
        Setup(hold, seats);

        await Assert.ThrowsAsync<DomainException>(() =>
            _handler.Handle(new CreateOrderFromHoldCommand(hold.Id), CancellationToken.None));
    }
}
