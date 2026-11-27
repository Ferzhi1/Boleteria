using Domain.Common;
using Domain.ValueObjects;

namespace Domain.Ordering.Entities;

public sealed class OrderItem : Entity<Guid>
{
    public Guid ConcertId { get; private set; }
    public Guid SeatId { get; private set; }
    public SeatCoordinate SeatCoordinate { get; private set; } = default!;
    public Money UnitPrice { get; private set; } = default!;

    private OrderItem()
    {
    }

    private OrderItem(
        Guid id,
        Guid concertId,
        Guid seatId,
        SeatCoordinate seatCoordinate,
        Money unitPrice) : base(id)
    {
        ConcertId = concertId;
        SeatId = seatId;
        SeatCoordinate = seatCoordinate;
        UnitPrice = unitPrice;
    }

    public static OrderItem Create(
        Guid concertId,
        Guid seatId,
        SeatCoordinate seatCoordinate,
        Money unitPrice)
    {
        if (concertId == Guid.Empty || seatId == Guid.Empty)
        {
            throw new DomainException("El concierto y el asiento son obligatorios en el ítem de la orden.", "invalid_order_item_ids");
        }

        ArgumentNullException.ThrowIfNull(seatCoordinate);
        ArgumentNullException.ThrowIfNull(unitPrice);

        return new OrderItem(Guid.NewGuid(), concertId, seatId, seatCoordinate, unitPrice);
    }
}
