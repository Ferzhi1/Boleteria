using Domain.Common;
using Domain.Ticketing.Enums;
using Domain.Ticketing.Events;
using Domain.ValueObjects;

namespace Domain.Ticketing.Entities;

public sealed class Ticket : AggregateRoot<Guid>
{
    public Guid OrderId { get; private set; }
    public Guid ConcertId { get; private set; }
    public Guid CustomerId { get; private set; }
    public Guid SeatId { get; private set; }
    public string SerialNumber { get; private set; } = string.Empty;
    public SeatCoordinate SeatCoordinate { get; private set; } = default!;
    public Money PricePaid { get; private set; } = default!;
    public string QrCodePayload { get; private set; } = string.Empty;
    public TicketStatus Status { get; private set; }
    public DateTime IssuedAtUtc { get; private set; }
    public DateTime? CheckedInAtUtc { get; private set; }

    private Ticket()
    {
    }

    private Ticket(
        Guid id,
        Guid orderId,
        Guid concertId,
        Guid customerId,
        Guid seatId,
        string serialNumber,
        SeatCoordinate seatCoordinate,
        Money pricePaid,
        string qrCodePayload,
        DateTime issuedAtUtc) : base(id)
    {
        OrderId = orderId;
        ConcertId = concertId;
        CustomerId = customerId;
        SeatId = seatId;
        SerialNumber = serialNumber;
        SeatCoordinate = seatCoordinate;
        PricePaid = pricePaid;
        QrCodePayload = qrCodePayload;
        Status = TicketStatus.Issued;
        IssuedAtUtc = issuedAtUtc;
    }

    public static Ticket Issue(
        Guid orderId,
        Guid concertId,
        Guid customerId,
        Guid seatId,
        SeatCoordinate seatCoordinate,
        Money pricePaid,
        string qrCodePayload,
        DateTime issuedAtUtc)
    {
        if (orderId == Guid.Empty || concertId == Guid.Empty || customerId == Guid.Empty || seatId == Guid.Empty)
        {
            throw new DomainException("Los identificadores de orden, concierto, cliente y asiento son obligatorios.", "invalid_ticket_references");
        }

        ArgumentNullException.ThrowIfNull(seatCoordinate);
        ArgumentNullException.ThrowIfNull(pricePaid);

        if (string.IsNullOrWhiteSpace(qrCodePayload))
        {
            throw new DomainException("El payload del código QR es obligatorio para emitir el boleto.", "qr_payload_required");
        }

        var ticketId = Guid.NewGuid();
        var serialNumber = $"TKT-{issuedAtUtc:yyyyMMdd}-{ticketId.ToString("N")[..8].ToUpperInvariant()}";

        var ticket = new Ticket(
            ticketId,
            orderId,
            concertId,
            customerId,
            seatId,
            serialNumber,
            seatCoordinate,
            pricePaid,
            qrCodePayload.Trim(),
            issuedAtUtc);

        ticket.RaiseDomainEvent(new TicketIssuedDomainEvent(
            ticket.Id,
            ticket.OrderId,
            ticket.ConcertId,
            ticket.CustomerId,
            ticket.SerialNumber));

        return ticket;
    }

    public void CheckIn(DateTime currentUtc)
    {
        if (Status == TicketStatus.CheckedIn)
        {
            throw new DomainException("Este boleto ya fue utilizado para ingresar al recinto.", "ticket_already_checked_in");
        }

        if (Status == TicketStatus.Cancelled)
        {
            throw new DomainException("No se puede registrar el ingreso con un boleto cancelado.", "ticket_cancelled");
        }

        Status = TicketStatus.CheckedIn;
        CheckedInAtUtc = currentUtc;

        RaiseDomainEvent(new TicketCheckedInDomainEvent(Id, ConcertId, currentUtc));
    }

    public void Cancel()
    {
        if (Status == TicketStatus.CheckedIn)
        {
            throw new DomainException("No se puede cancelar un boleto que ya registró ingreso al concierto.", "cannot_cancel_used_ticket");
        }

        Status = TicketStatus.Cancelled;
    }
}
