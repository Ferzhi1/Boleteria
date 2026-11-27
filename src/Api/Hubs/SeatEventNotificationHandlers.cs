using Application.Common.Events;
using Application.Interfaces.Ticketing;
using Domain.Ticketing.Events;
using MediatR;
using Microsoft.AspNetCore.SignalR;

namespace Api.Hubs;

public sealed class SeatsHeldNotificationHandler(IHubContext<SeatHub> hubContext)
    : INotificationHandler<DomainEventNotification<SeatsHeldDomainEvent>>
{
    public async Task Handle(
        DomainEventNotification<SeatsHeldDomainEvent> notification,
        CancellationToken cancellationToken)
    {
        var domainEvent = notification.DomainEvent;
        var payload = new SeatHeldNotification(
            domainEvent.ConcertId,
            domainEvent.SeatHoldId,
            domainEvent.SeatIds,
            domainEvent.ExpiresAtUtc);

        await hubContext.Clients
            .Group(SeatHub.GetConcertGroupName(domainEvent.ConcertId))
            .SendAsync("SeatHeld", payload, cancellationToken);
    }
}

public sealed class SeatHoldExpiredNotificationHandler(IHubContext<SeatHub> hubContext)
    : INotificationHandler<DomainEventNotification<SeatHoldExpiredDomainEvent>>
{
    public async Task Handle(
        DomainEventNotification<SeatHoldExpiredDomainEvent> notification,
        CancellationToken cancellationToken)
    {
        var domainEvent = notification.DomainEvent;
        var payload = new SeatReleasedNotification(
            domainEvent.ConcertId,
            domainEvent.SeatHoldId,
            domainEvent.SeatIds);

        await hubContext.Clients
            .Group(SeatHub.GetConcertGroupName(domainEvent.ConcertId))
            .SendAsync("SeatReleased", payload, cancellationToken);
    }
}

public sealed class SeatHoldConfirmedNotificationHandler(
    IHubContext<SeatHub> hubContext,
    ISeatHoldRepository seatHoldRepository)
    : INotificationHandler<DomainEventNotification<SeatHoldConfirmedDomainEvent>>
{
    public async Task Handle(
        DomainEventNotification<SeatHoldConfirmedDomainEvent> notification,
        CancellationToken cancellationToken)
    {
        var domainEvent = notification.DomainEvent;
        var hold = await seatHoldRepository.GetByIdAsync(domainEvent.SeatHoldId, cancellationToken);
        if (hold is null)
        {
            return;
        }

        var payload = new SeatSoldNotification(
            domainEvent.ConcertId,
            domainEvent.SeatHoldId,
            hold.SeatIds);

        await hubContext.Clients
            .Group(SeatHub.GetConcertGroupName(domainEvent.ConcertId))
            .SendAsync("SeatSold", payload, cancellationToken);
    }
}
