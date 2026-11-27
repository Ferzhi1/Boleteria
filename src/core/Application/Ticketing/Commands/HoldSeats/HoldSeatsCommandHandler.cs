using Application.Common.Exceptions;
using Application.Interfaces;
using Application.Interfaces.Ticketing;
using Application.Ticketing.DTOs;
using AutoMapper;
using Domain.Common;
using Domain.Ticketing.Entities;
using MediatR;

namespace Application.Ticketing.Commands.HoldSeats;

public sealed class HoldSeatsCommandHandler : IRequestHandler<HoldSeatsCommand, SeatHoldDto>
{
    private static readonly TimeSpan HoldDuration = TimeSpan.FromMinutes(10);

    private readonly ISeatRepository _seatRepository;
    private readonly ISeatHoldRepository _seatHoldRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IMapper _mapper;

    public HoldSeatsCommandHandler(
        ISeatRepository seatRepository,
        ISeatHoldRepository seatHoldRepository,
        IUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider,
        IMapper mapper)
    {
        _seatRepository = seatRepository;
        _seatHoldRepository = seatHoldRepository;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
        _mapper = mapper;
    }

    public async Task<SeatHoldDto> Handle(HoldSeatsCommand request, CancellationToken cancellationToken)
    {
        var seats = await _seatRepository.GetByIdsAsync(request.SeatIds, cancellationToken);

        if (seats.Count != request.SeatIds.Distinct().Count())
        {
            throw new NotFoundException(nameof(ConcertSeat), "uno o más asientos solicitados");
        }

        if (seats.Any(s => s.ConcertId != request.ConcertId))
        {
            throw new DomainException("Todos los asientos deben pertenecer al concierto indicado.", "seat_concert_mismatch");
        }

        var hold = SeatHold.Create(
            request.ConcertId,
            request.CustomerId,
            request.SeatIds,
            _dateTimeProvider.UtcNow,
            HoldDuration);

        foreach (var seat in seats)
        {
            seat.Hold(hold.Id);
            _seatRepository.Update(seat);
        }

        await _seatHoldRepository.AddAsync(hold, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return _mapper.Map<SeatHoldDto>(hold);
    }
}
