using Domain.Common;

namespace Domain.Ticketing.Events;

public sealed record SeatsHeldDomainEvent(
    Guid SeatHoldId,
    Guid ConcertId,
    Guid CustomerId,
    IReadOnlyCollection<Guid> SeatIds,
    DateTime ExpiresAtUtc) : DomainEventBase;

public sealed record SeatHoldConfirmedDomainEvent(
    Guid SeatHoldId,
    Guid ConcertId,
    Guid CustomerId) : DomainEventBase;

public sealed record SeatHoldExpiredDomainEvent(
    Guid SeatHoldId,
    Guid ConcertId,
    IReadOnlyCollection<Guid> SeatIds) : DomainEventBase;

public sealed record TicketIssuedDomainEvent(
    Guid TicketId,
    Guid OrderId,
    Guid ConcertId,
    Guid CustomerId,
    string SerialNumber) : DomainEventBase;

public sealed record TicketCheckedInDomainEvent(
    Guid TicketId,
    Guid ConcertId,
    DateTime CheckedInAtUtc) : DomainEventBase;
