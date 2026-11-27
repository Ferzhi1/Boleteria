using Domain.Common;
using Domain.ValueObjects;

namespace Domain.Ordering.Events;

public sealed record OrderCreatedDomainEvent(
    Guid OrderId,
    Guid CustomerId,
    Guid SeatHoldId,
    Money TotalAmount) : DomainEventBase;

public sealed record OrderPaidDomainEvent(
    Guid OrderId,
    Guid CustomerId,
    Guid SeatHoldId,
    string PaymentReference,
    DateTime PaidAtUtc) : DomainEventBase;

public sealed record OrderCancelledDomainEvent(
    Guid OrderId,
    Guid CustomerId,
    Guid SeatHoldId,
    string Reason) : DomainEventBase;
