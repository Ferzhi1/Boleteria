using System.Net;
using System.Net.Http.Json;
using Api.Endpoints;
using Api.Hubs;
using Application.Ordering.Commands.CreateOrderFromHold;
using Application.Ordering.DTOs;
using Application.Ticketing.Commands.HoldSeats;
using Application.Ticketing.DTOs;
using Microsoft.AspNetCore.SignalR.Client;

namespace Api.IntegrationTests.Hubs;

public sealed class SeatHubIntegrationTests : IAsyncLifetime
{
    private readonly ConcertTicketingWebApplicationFactory _factory = new();
    private HttpClient _client = default!;

    public Task InitializeAsync()
    {
        _client = _factory.CreateClient();
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
    }

    [Fact]
    public async Task SeatHub_WhenSeatsHeldAndPaid_BroadcastsSeatHeldAndSeatSoldToConcertGroup()
    {
        // Arrange
        var concert = await _factory.SeedConcertWithSeatsAsync(rowsCount: 1, seatsPerRow: 2);
        var customer = await _factory.SeedCustomerAsync("signalr@ejemplo.com");

        var heldTcs = new TaskCompletionSource<SeatHeldNotification>(TaskCreationOptions.RunContinuationsAsynchronously);
        var soldTcs = new TaskCompletionSource<SeatSoldNotification>(TaskCreationOptions.RunContinuationsAsynchronously);

        await using var hubConnection = new HubConnectionBuilder()
            .WithUrl(new Uri(_client.BaseAddress!, "/hubs/seats"), options =>
            {
                options.HttpMessageHandlerFactory = _ => _factory.Server.CreateHandler();
            })
            .Build();

        hubConnection.On<SeatHeldNotification>("SeatHeld", notification => heldTcs.TrySetResult(notification));
        hubConnection.On<SeatSoldNotification>("SeatSold", notification => soldTcs.TrySetResult(notification));

        await hubConnection.StartAsync();
        await hubConnection.InvokeAsync("JoinConcertGroup", concert.ConcertId);

        var targetSeatId = concert.SeatIds[0];

        // Act 1: Hold seat -> expect SeatHeld notification
        var holdResponse = await _client.PostAsJsonAsync(
            "/api/holds",
            new HoldSeatsCommand(concert.ConcertId, customer.Id, [targetSeatId]));
        Assert.Equal(HttpStatusCode.Created, holdResponse.StatusCode);
        var hold = await holdResponse.Content.ReadFromJsonAsync<SeatHoldDto>();
        Assert.NotNull(hold);

        var heldNotification = await heldTcs.Task.WaitAsync(TimeSpan.FromSeconds(5));

        // Assert 1
        Assert.Equal(concert.ConcertId, heldNotification.ConcertId);
        Assert.Equal(hold.Id, heldNotification.SeatHoldId);
        Assert.Contains(targetSeatId, heldNotification.SeatIds);

        // Act 2: Create order and pay -> expect SeatSold notification
        var orderResponse = await _client.PostAsJsonAsync(
            "/api/orders",
            new CreateOrderFromHoldCommand(hold.Id));
        Assert.Equal(HttpStatusCode.Created, orderResponse.StatusCode);
        var order = await orderResponse.Content.ReadFromJsonAsync<OrderDto>();
        Assert.NotNull(order);

        var payResponse = await _client.PostAsJsonAsync(
            $"/api/orders/{order.Id}/pay",
            new PayOrderRequest("tok_visa_dev"));
        Assert.Equal(HttpStatusCode.OK, payResponse.StatusCode);

        var soldNotification = await soldTcs.Task.WaitAsync(TimeSpan.FromSeconds(5));

        // Assert 2
        Assert.Equal(concert.ConcertId, soldNotification.ConcertId);
        Assert.Equal(hold.Id, soldNotification.SeatHoldId);
        Assert.Contains(targetSeatId, soldNotification.SeatIds);
    }

    [Fact]
    public async Task SeatHub_WhenExpiredHoldReleased_BroadcastsSeatReleasedToConcertGroup()
    {
        // Arrange
        var concert = await _factory.SeedConcertWithSeatsAsync(rowsCount: 1, seatsPerRow: 2);
        var customer = await _factory.SeedCustomerAsync("signalr-release@ejemplo.com");
        var hold = await _factory.SeedExpiredHoldAsync(concert.ConcertId, customer.Id, [concert.SeatIds[0]]);

        var releasedTcs = new TaskCompletionSource<SeatReleasedNotification>(TaskCreationOptions.RunContinuationsAsynchronously);

        await using var hubConnection = new HubConnectionBuilder()
            .WithUrl(new Uri(_client.BaseAddress!, "/hubs/seats"), options =>
            {
                options.HttpMessageHandlerFactory = _ => _factory.Server.CreateHandler();
            })
            .Build();

        hubConnection.On<SeatReleasedNotification>("SeatReleased", notification => releasedTcs.TrySetResult(notification));

        await hubConnection.StartAsync();
        await hubConnection.InvokeAsync("JoinConcertGroup", concert.ConcertId);

        // Act
        var releaseResponse = await _client.PostAsync("/api/holds/release-expired", null);
        Assert.Equal(HttpStatusCode.OK, releaseResponse.StatusCode);

        var releasedNotification = await releasedTcs.Task.WaitAsync(TimeSpan.FromSeconds(5));

        // Assert
        Assert.Equal(concert.ConcertId, releasedNotification.ConcertId);
        Assert.Equal(hold.Id, releasedNotification.SeatHoldId);
        Assert.Contains(concert.SeatIds[0], releasedNotification.SeatIds);
    }
}
