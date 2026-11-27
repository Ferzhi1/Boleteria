using Domain.Common;

namespace Domain.Identity.Events;

public sealed record CustomerRegisteredDomainEvent(
    Guid CustomerId,
    string FullName,
    string Email) : DomainEventBase;
