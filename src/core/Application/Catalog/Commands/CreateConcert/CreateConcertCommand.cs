using Application.Common.Messaging;

namespace Application.Catalog.Commands.CreateConcert;

public sealed record CreateConcertCommand(
    string Title,
    string ArtistName,
    string Description,
    DateTime EventDateUtc,
    Guid VenueId,
    IReadOnlyList<CreateConcertTierRequest> Tiers) : ICommand<Guid>;

public sealed record CreateConcertTierRequest(
    string Name,
    decimal PriceAmount,
    string Currency,
    int AllocatedCapacity);
