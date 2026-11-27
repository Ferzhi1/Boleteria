namespace Application.Ordering.DTOs;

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
