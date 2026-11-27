using Microsoft.AspNetCore.SignalR.Client;
using UI.Client.Contracts;

namespace UI.Client.Services;

public sealed record ApiClientOptions(string ApiBaseUrl);

/// <summary>
/// Cliente SignalR para suscribirse al mapa de asientos en tiempo real de un concierto.
/// Soporta reconexión automática y re-suscripción al grupo del concierto activo.
/// </summary>
public sealed class SeatHubClient(ApiClientOptions options) : ISeatHubClient
{
    private readonly string _hubUrl = $"{options.ApiBaseUrl.TrimEnd('/')}/hubs/seats";
    private HubConnection? _hubConnection;
    private Guid? _currentConcertId;

    public event Func<SeatHeldNotification, Task>? OnSeatHeld;
    public event Func<SeatReleasedNotification, Task>? OnSeatReleased;
    public event Func<SeatSoldNotification, Task>? OnSeatSold;
    public event Func<Task>? OnReconnected;

    public async Task ConnectToConcertAsync(Guid concertId, CancellationToken ct = default)
    {
        if (_hubConnection is null)
        {
            _hubConnection = new HubConnectionBuilder()
                .WithUrl(_hubUrl)
                .WithAutomaticReconnect()
                .Build();

            _hubConnection.On<SeatHeldNotification>("SeatHeld", async payload =>
            {
                if (OnSeatHeld is not null)
                {
                    await OnSeatHeld.Invoke(payload);
                }
            });

            _hubConnection.On<SeatReleasedNotification>("SeatReleased", async payload =>
            {
                if (OnSeatReleased is not null)
                {
                    await OnSeatReleased.Invoke(payload);
                }
            });

            _hubConnection.On<SeatSoldNotification>("SeatSold", async payload =>
            {
                if (OnSeatSold is not null)
                {
                    await OnSeatSold.Invoke(payload);
                }
            });

            _hubConnection.Reconnected += async _ =>
            {
                if (_currentConcertId.HasValue && _hubConnection.State == HubConnectionState.Connected)
                {
                    await _hubConnection.InvokeAsync("JoinConcertGroup", _currentConcertId.Value);
                }

                if (OnReconnected is not null)
                {
                    await OnReconnected.Invoke();
                }
            };
        }

        if (_hubConnection.State == HubConnectionState.Disconnected)
        {
            await _hubConnection.StartAsync(ct);
        }

        if (_currentConcertId.HasValue && _currentConcertId.Value != concertId)
        {
            await _hubConnection.InvokeAsync("LeaveConcertGroup", _currentConcertId.Value, ct);
        }

        _currentConcertId = concertId;
        await _hubConnection.InvokeAsync("JoinConcertGroup", concertId, ct);
    }

    public async Task DisconnectAsync(CancellationToken ct = default)
    {
        if (_hubConnection is null)
        {
            return;
        }

        if (_currentConcertId.HasValue && _hubConnection.State == HubConnectionState.Connected)
        {
            try
            {
                await _hubConnection.InvokeAsync("LeaveConcertGroup", _currentConcertId.Value, ct);
            }
            catch
            {
                // Ignorar errores al abandonar el grupo durante el cierre o navegación.
            }
        }

        _currentConcertId = null;

        if (_hubConnection.State != HubConnectionState.Disconnected)
        {
            await _hubConnection.StopAsync(ct);
        }
    }

    public async ValueTask DisposeAsync()
    {
        await DisconnectAsync();

        if (_hubConnection is not null)
        {
            await _hubConnection.DisposeAsync();
            _hubConnection = null;
        }
    }
}
