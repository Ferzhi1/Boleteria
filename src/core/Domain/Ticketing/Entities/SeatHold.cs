using Domain.Common;
using Domain.Ticketing.Enums;
using Domain.Ticketing.Events;

namespace Domain.Ticketing.Entities;

public sealed class SeatHold : AggregateRoot<Guid>
{
    public const int MaxSeatsPerHold = 8;

    private readonly List<Guid> _seatIds = [];

    public Guid ConcertId { get; private set; }
    public Guid CustomerId { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime ExpiresAtUtc { get; private set; }
    public SeatHoldStatus Status { get; private set; }
    public IReadOnlyCollection<Guid> SeatIds => _seatIds.AsReadOnly();

    private SeatHold()
    {
    }

    private SeatHold(
        Guid id,
        Guid concertId,
        Guid customerId,
        IEnumerable<Guid> seatIds,
        DateTime createdAtUtc,
        DateTime expiresAtUtc) : base(id)
    {
        ConcertId = concertId;
        CustomerId = customerId;
        _seatIds.AddRange(seatIds);
        CreatedAtUtc = createdAtUtc;
        ExpiresAtUtc = expiresAtUtc;
        Status = SeatHoldStatus.Active;
    }

    public static SeatHold Create(
        Guid concertId,
        Guid customerId,
        IReadOnlyCollection<Guid> seatIds,
        DateTime currentUtc,
        TimeSpan holdDuration)
    {
        if (concertId == Guid.Empty)
        {
            throw new DomainException("El concierto es obligatorio para bloquear asientos.", "concert_id_required");
        }

        if (customerId == Guid.Empty)
        {
            throw new DomainException("El cliente es obligatorio para bloquear asientos.", "customer_id_required");
        }

        ArgumentNullException.ThrowIfNull(seatIds);

        var distinctSeatIds = seatIds.Where(id => id != Guid.Empty).Distinct().ToList();
        if (distinctSeatIds.Count == 0)
        {
            throw new DomainException("Debe seleccionar al menos un asiento para reservar.", "seats_required");
        }

        if (distinctSeatIds.Count > MaxSeatsPerHold)
        {
            throw new DomainException($"No se pueden reservar más de {MaxSeatsPerHold} asientos por operación.", "max_seats_exceeded");
        }

        if (holdDuration <= TimeSpan.Zero)
        {
            throw new DomainException("La duración de la reserva temporal debe ser mayor que cero.", "invalid_hold_duration");
        }

        var expiresAt = currentUtc.Add(holdDuration);
        var hold = new SeatHold(Guid.NewGuid(), concertId, customerId, distinctSeatIds, currentUtc, expiresAt);

        hold.RaiseDomainEvent(new SeatsHeldDomainEvent(
            hold.Id,
            hold.ConcertId,
            hold.CustomerId,
            hold.SeatIds,
            hold.ExpiresAtUtc));

        return hold;
    }

    public bool IsExpired(DateTime currentUtc) => currentUtc >= ExpiresAtUtc;

    public void Confirm(DateTime currentUtc)
    {
        if (Status != SeatHoldStatus.Active)
        {
            throw new DomainException($"La reserva temporal no está activa (Estado: {Status}).", "hold_not_active");
        }

        if (IsExpired(currentUtc))
        {
            Status = SeatHoldStatus.Expired;
            throw new DomainException("El tiempo de reserva de los asientos ha expirado.", "seat_hold_expired");
        }

        Status = SeatHoldStatus.Confirmed;
        RaiseDomainEvent(new SeatHoldConfirmedDomainEvent(Id, ConcertId, CustomerId));
    }

    public void MarkAsExpired()
    {
        if (Status != SeatHoldStatus.Active)
        {
            return;
        }

        Status = SeatHoldStatus.Expired;
        RaiseDomainEvent(new SeatHoldExpiredDomainEvent(Id, ConcertId, SeatIds));
    }

    public void Release()
    {
        if (Status != SeatHoldStatus.Active)
        {
            throw new DomainException("Solo una reserva activa puede ser liberada manualmente.", "hold_not_active");
        }

        Status = SeatHoldStatus.Released;
    }
}
