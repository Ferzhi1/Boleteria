using UI.Client.Contracts;

namespace UI.Client.Services;

public interface ISeatHubClient : IAsyncDisposable
{
    event Func<SeatHeldNotification, Task>? OnSeatHeld;
    event Func<SeatReleasedNotification, Task>? OnSeatReleased;
    event Func<SeatSoldNotification, Task>? OnSeatSold;
    event Func<Task>? OnReconnected;

    Task ConnectToConcertAsync(Guid concertId, CancellationToken ct = default);
    Task DisconnectAsync(CancellationToken ct = default);
}
