using Domain.Common;
using Domain.Ticketing.Enums;
using Domain.ValueObjects;

namespace Domain.Ticketing.Entities;

public sealed class ConcertSeat : AggregateRoot<Guid>
{
    public Guid ConcertId { get; private set; }
    public Guid TicketTierId { get; private set; }
    public SeatCoordinate Coordinate { get; private set; } = default!;
    public Money Price { get; private set; } = default!;
    public SeatStatus Status { get; private set; }
    public Guid? CurrentHoldId { get; private set; }
    public int Version { get; private set; }

    private ConcertSeat()
    {
    }

    private ConcertSeat(
        Guid id,
        Guid concertId,
        Guid ticketTierId,
        SeatCoordinate coordinate,
        Money price) : base(id)
    {
        ConcertId = concertId;
        TicketTierId = ticketTierId;
        Coordinate = coordinate;
        Price = price;
        Status = SeatStatus.Available;
        Version = 1;
    }

    public static ConcertSeat Create(
        Guid concertId,
        Guid ticketTierId,
        SeatCoordinate coordinate,
        Money price)
    {
        if (concertId == Guid.Empty)
        {
            throw new DomainException("El identificador del concierto es obligatorio.", "concert_id_required");
        }

        if (ticketTierId == Guid.Empty)
        {
            throw new DomainException("El identificador de la categoría (Tier) es obligatorio.", "tier_id_required");
        }

        ArgumentNullException.ThrowIfNull(coordinate);
        ArgumentNullException.ThrowIfNull(price);

        return new ConcertSeat(Guid.NewGuid(), concertId, ticketTierId, coordinate, price);
    }

    public void Hold(Guid holdId)
    {
        if (holdId == Guid.Empty)
        {
            throw new DomainException("El identificador de reserva temporal no es válido.", "invalid_hold_id");
        }

        if (Status != SeatStatus.Available)
        {
            throw new DomainException($"El asiento '{Coordinate}' no está disponible (Estado: {Status}).", "seat_not_available");
        }

        Status = SeatStatus.Held;
        CurrentHoldId = holdId;
        Version++;
    }

    public void ConfirmSale(Guid holdId)
    {
        if (Status != SeatStatus.Held || CurrentHoldId != holdId)
        {
            throw new DomainException(
                $"El asiento '{Coordinate}' no posee un bloqueo activo válido para confirmar la venta.",
                "invalid_seat_hold_confirmation");
        }

        Status = SeatStatus.Sold;
        Version++;
    }

    public void ReleaseHold()
    {
        if (Status != SeatStatus.Held)
        {
            throw new DomainException($"Solo un asiento bloqueado puede liberarse (Estado actual: {Status}).", "seat_not_held");
        }

        Status = SeatStatus.Available;
        CurrentHoldId = null;
        Version++;
    }
}
