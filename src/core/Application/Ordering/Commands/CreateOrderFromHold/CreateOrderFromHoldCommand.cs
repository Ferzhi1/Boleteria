using Application.Common.Exceptions;
using Application.Common.Messaging;
using Application.Interfaces;
using Application.Interfaces.Ordering;
using Application.Interfaces.Ticketing;
using Application.Ordering.DTOs;
using AutoMapper;
using Domain.Common;
using Domain.Ordering.Entities;
using Domain.Ticketing.Enums;
using FluentValidation;
using MediatR;

namespace Application.Ordering.Commands.CreateOrderFromHold;

public sealed record CreateOrderFromHoldCommand(Guid SeatHoldId) : ICommand<OrderDto>;

public sealed class CreateOrderFromHoldCommandValidator : AbstractValidator<CreateOrderFromHoldCommand>
{
    public CreateOrderFromHoldCommandValidator()
    {
        RuleFor(x => x.SeatHoldId).NotEmpty();
    }
}

public sealed class CreateOrderFromHoldCommandHandler : IRequestHandler<CreateOrderFromHoldCommand, OrderDto>
{
    private readonly ISeatHoldRepository _seatHoldRepository;
    private readonly ISeatRepository _seatRepository;
    private readonly IOrderRepository _orderRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IMapper _mapper;

    public CreateOrderFromHoldCommandHandler(
        ISeatHoldRepository seatHoldRepository,
        ISeatRepository seatRepository,
        IOrderRepository orderRepository,
        IUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider,
        IMapper mapper)
    {
        _seatHoldRepository = seatHoldRepository;
        _seatRepository = seatRepository;
        _orderRepository = orderRepository;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
        _mapper = mapper;
    }

    public async Task<OrderDto> Handle(CreateOrderFromHoldCommand request, CancellationToken cancellationToken)
    {
        var hold = await _seatHoldRepository.GetByIdAsync(request.SeatHoldId, cancellationToken)
            ?? throw new NotFoundException(nameof(Domain.Ticketing.Entities.SeatHold), request.SeatHoldId);

        var now = _dateTimeProvider.UtcNow;
        if (hold.Status != SeatHoldStatus.Active || hold.IsExpired(now))
        {
            throw new DomainException("La reserva temporal no está activa o ya expiró.", "hold_not_active");
        }

        var seats = await _seatRepository.GetByIdsAsync(hold.SeatIds, cancellationToken);
        if (seats.Any(s => s.CurrentHoldId != hold.Id))
        {
            throw new DomainException("Los asientos de la reserva ya no están bloqueados a su favor.", "hold_seats_mismatch");
        }

        var items = seats
            .Select(seat => OrderItem.Create(
                seat.ConcertId,
                seat.Id,
                Domain.ValueObjects.SeatCoordinate.Create(seat.Coordinate.SectionName, seat.Coordinate.Row, seat.Coordinate.SeatNumber),
                Domain.ValueObjects.Money.Create(seat.Price.Amount, seat.Price.Currency)))
            .ToList();

        var order = Order.Create(hold.CustomerId, hold.Id, items, now);

        await _orderRepository.AddAsync(order, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return _mapper.Map<OrderDto>(order);
    }
}
