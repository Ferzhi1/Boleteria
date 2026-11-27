using Application.Common.Events;
using Application.Common.Exceptions;
using Application.Interfaces;
using Application.Interfaces.Catalog;
using Application.Interfaces.Services;
using Application.Interfaces.Ticketing;
using Domain.Catalog.Enums;
using Domain.Ordering.Events;
using Domain.Ticketing.Entities;
using Domain.Ticketing.Enums;
using MediatR;

namespace Application.Ordering.EventHandlers;

/// <summary>
/// Completa el cumplimiento de la orden al confirmarse el pago:
/// confirma el SeatHold, marca los asientos como vendidos, descuenta cupo en el tier y emite los boletos QR.
/// </summary>
public sealed class OrderPaidDomainEventHandler : INotificationHandler<DomainEventNotification<OrderPaidDomainEvent>>
{
    private readonly ISeatHoldRepository _seatHoldRepository;
    private readonly ISeatRepository _seatRepository;
    private readonly IConcertRepository _concertRepository;
    private readonly ITicketRepository _ticketRepository;
    private readonly IQrCodeGenerator _qrCodeGenerator;
    private readonly IUnitOfWork _unitOfWork;

    public OrderPaidDomainEventHandler(
        ISeatHoldRepository seatHoldRepository,
        ISeatRepository seatRepository,
        IConcertRepository concertRepository,
        ITicketRepository ticketRepository,
        IQrCodeGenerator qrCodeGenerator,
        IUnitOfWork unitOfWork)
    {
        _seatHoldRepository = seatHoldRepository;
        _seatRepository = seatRepository;
        _concertRepository = concertRepository;
        _ticketRepository = ticketRepository;
        _qrCodeGenerator = qrCodeGenerator;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(
        DomainEventNotification<OrderPaidDomainEvent> notification,
        CancellationToken cancellationToken)
    {
        var domainEvent = notification.DomainEvent;

        var hold = await _seatHoldRepository.GetByIdAsync(domainEvent.SeatHoldId, cancellationToken)
            ?? throw new NotFoundException(nameof(SeatHold), domainEvent.SeatHoldId);

        if (hold.Status == SeatHoldStatus.Confirmed)
        {
            return;
        }

        hold.Confirm(domainEvent.PaidAtUtc);
        _seatHoldRepository.Update(hold);

        var seats = await _seatRepository.GetByIdsAsync(hold.SeatIds, cancellationToken);
        var concert = await _concertRepository.GetByIdAsync(hold.ConcertId, cancellationToken);

        var tickets = new List<Ticket>(seats.Count);
        foreach (var seat in seats)
        {
            seat.ConfirmSale(hold.Id);
            _seatRepository.Update(seat);

            var qrPayload = _qrCodeGenerator.GeneratePayload(
                seat.Id,
                $"{domainEvent.OrderId:N}"[..12],
                seat.ConcertId);

            tickets.Add(Ticket.Issue(
                domainEvent.OrderId,
                seat.ConcertId,
                domainEvent.CustomerId,
                seat.Id,
                Domain.ValueObjects.SeatCoordinate.Create(seat.Coordinate.SectionName, seat.Coordinate.Row, seat.Coordinate.SeatNumber),
                Domain.ValueObjects.Money.Create(seat.Price.Amount, seat.Price.Currency),
                qrPayload,
                domainEvent.PaidAtUtc));
        }

        if (concert is not null)
        {
            foreach (var group in seats.GroupBy(s => s.TicketTierId))
            {
                var tier = concert.TicketTiers.FirstOrDefault(t => t.Id == group.Key);
                tier?.RegisterSale(group.Count());
            }

            if (concert.Status == ConcertStatus.OnSale && concert.TicketTiers.All(t => t.RemainingCapacity == 0))
            {
                concert.MarkAsSoldOut();
            }

            _concertRepository.Update(concert);
        }

        await _ticketRepository.AddRangeAsync(tickets, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
