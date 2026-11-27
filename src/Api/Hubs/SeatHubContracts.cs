namespace Api.Hubs;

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
