using Application.Common.Messaging;
using Application.Interfaces;
using Application.Interfaces.Ticketing;
using MediatR;

namespace Application.Ticketing.Commands.ReleaseExpiredHolds;

/// <summary>Libera los asientos de las reservas temporales vencidas. Devuelve la cantidad de reservas expiradas.</summary>
public sealed record ReleaseExpiredHoldsCommand : ICommand<int>;

public sealed class ReleaseExpiredHoldsCommandHandler : IRequestHandler<ReleaseExpiredHoldsCommand, int>
{
    private readonly ISeatHoldRepository _seatHoldRepository;
    private readonly ISeatRepository _seatRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;

    public ReleaseExpiredHoldsCommandHandler(
        ISeatHoldRepository seatHoldRepository,
        ISeatRepository seatRepository,
        IUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider)
    {
        _seatHoldRepository = seatHoldRepository;
        _seatRepository = seatRepository;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<int> Handle(ReleaseExpiredHoldsCommand request, CancellationToken cancellationToken)
    {
        var expiredHolds = await _seatHoldRepository.GetExpiredActiveAsync(
            _dateTimeProvider.UtcNow, cancellationToken);

        foreach (var hold in expiredHolds)
        {
            hold.MarkAsExpired();
            _seatHoldRepository.Update(hold);

            var seats = await _seatRepository.GetByIdsAsync(hold.SeatIds, cancellationToken);
            foreach (var seat in seats.Where(s => s.CurrentHoldId == hold.Id))
            {
                seat.ReleaseHold();
                _seatRepository.Update(seat);
            }
        }

        if (expiredHolds.Count > 0)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return expiredHolds.Count;
    }
}
