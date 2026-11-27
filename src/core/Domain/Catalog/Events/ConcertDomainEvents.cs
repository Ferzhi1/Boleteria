using Domain.Common;

namespace Domain.Catalog.Events;

public sealed record ConcertCreatedDomainEvent(
    Guid ConcertId,
    string Title,
    string ArtistName,
    DateTime EventDateUtc) : DomainEventBase;

public sealed record ConcertPublishedDomainEvent(
    Guid ConcertId,
    string Title,
    DateTime EventDateUtc) : DomainEventBase;

public sealed record ConcertCancelledDomainEvent(
    Guid ConcertId,
    string Reason) : DomainEventBase;
