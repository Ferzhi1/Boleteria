namespace Application.Ticketing.DTOs;

public sealed record SeatHoldDto(
    Guid Id,
    Guid ConcertId,
    Guid CustomerId,
    IReadOnlyList<Guid> SeatIds,
    DateTime ExpiresAtUtc,
    string Status);

public sealed record TicketDto(
    Guid Id,
    Guid ConcertId,
    Guid SeatId,
    string SerialNumber,
    string SeatDescription,
    decimal PriceAmount,
    string Currency,
    string QrCodePayload,
    string Status);

public sealed record SeatDto(
    Guid Id,
    Guid ConcertId,
    Guid TicketTierId,
    string SeatDescription,
    decimal PriceAmount,
    string Currency,
    string Status);
