namespace UI.Client.Contracts;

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

public sealed record SeatDto(
    Guid Id,
    Guid ConcertId,
    Guid TicketTierId,
    string SeatDescription,
    decimal PriceAmount,
    string Currency,
    string Status);

public sealed record SeatHoldDto(
    Guid Id,
    Guid ConcertId,
    Guid CustomerId,
    IReadOnlyList<Guid> SeatIds,
    DateTime ExpiresAtUtc,
    string Status);

public sealed record OrderDto(
    Guid Id,
    Guid CustomerId,
    Guid SeatHoldId,
    string Status,
    decimal TotalAmount,
    string Currency,
    DateTime CreatedAtUtc,
    IReadOnlyList<OrderItemDto> Items);

public sealed record OrderItemDto(
    Guid Id,
    Guid ConcertId,
    Guid SeatId,
    string SeatDescription,
    decimal UnitPriceAmount,
    string Currency);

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

public sealed record CustomerDto(
    Guid Id,
    string FirstName,
    string LastName,
    string FullName,
    string Email,
    string PhoneNumber,
    bool IsActive);

public sealed record SeatHeldNotification(
    Guid ConcertId,
    Guid SeatHoldId,
    IReadOnlyCollection<Guid> SeatIds,
    DateTime ExpiresAtUtc);

public sealed record SeatReleasedNotification(
    Guid ConcertId,
    Guid SeatHoldId,
    IReadOnlyCollection<Guid> SeatIds);

public sealed record SeatSoldNotification(
    Guid ConcertId,
    Guid SeatHoldId,
    IReadOnlyCollection<Guid> SeatIds);

public sealed class RegisterCustomerModel
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
}

public sealed class PaymentFormModel
{
    public string PaymentMethodToken { get; set; } = "tok_visa_dev";
}

public sealed record HoldSeatsRequestModel(
    Guid ConcertId,
    Guid CustomerId,
    IReadOnlyList<Guid> SeatIds);
