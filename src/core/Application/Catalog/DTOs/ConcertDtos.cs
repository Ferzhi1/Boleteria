namespace Application.Catalog.DTOs;

public sealed record ConcertDto(
    Guid Id,
    string Title,
    string ArtistName,
    string Description,
    DateTime EventDateUtc,
    Guid VenueId,
    string Status,
    IReadOnlyList<TicketTierDto> TicketTiers);

public sealed record TicketTierDto(
    Guid Id,
    string Name,
    decimal PriceAmount,
    string Currency,
    int AllocatedCapacity,
    int RemainingCapacity);
