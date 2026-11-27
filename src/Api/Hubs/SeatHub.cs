using Microsoft.AspNetCore.SignalR;

namespace Api.Hubs;

/// <summary>
/// Hub de SignalR para transmitir cambios de disponibilidad de asientos por concierto en tiempo real.
/// </summary>
public sealed class SeatHub : Hub
{
    public static string GetConcertGroupName(Guid concertId) => $"concert-{concertId}";

    public Task JoinConcertGroup(Guid concertId)
        => Groups.AddToGroupAsync(Context.ConnectionId, GetConcertGroupName(concertId));

    public Task LeaveConcertGroup(Guid concertId)
        => Groups.RemoveFromGroupAsync(Context.ConnectionId, GetConcertGroupName(concertId));
}
