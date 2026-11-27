using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Api.Endpoints;
using Application.Identity.Commands.RegisterCustomer;
using Application.Ordering.Commands.CreateOrderFromHold;
using Application.Ordering.DTOs;
using Application.Ticketing.Commands.HoldSeats;
using Application.Ticketing.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace Api.IntegrationTests.Ticketing;

public sealed class TicketingAndOrderingEndpointsTests : IAsyncLifetime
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
    public async Task GetConcertSeats_WhenConcertExists_Returns200WithSeatList()
    {
        // Arrange
        var seeded = await _factory.SeedConcertWithSeatsAsync(rowsCount: 1, seatsPerRow: 3);

        // Act
        var response = await _client.GetAsync($"/api/concerts/{seeded.ConcertId}/seats");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var seats = await response.Content.ReadFromJsonAsync<IReadOnlyList<SeatDto>>();
        Assert.NotNull(seats);
        Assert.Equal(3, seats.Count);
        Assert.All(seats, seat => Assert.Equal("Available", seat.Status));
    }

    [Fact]
    public async Task HoldSeats_WithAvailableSeats_Returns201CreatedWithHoldDto()
    {
        // Arrange
        var concert = await _factory.SeedConcertWithSeatsAsync(rowsCount: 1, seatsPerRow: 2);
        var customer = await _factory.SeedCustomerAsync("hold@ejemplo.com");
        var command = new HoldSeatsCommand(concert.ConcertId, customer.Id, [concert.SeatIds[0]]);

        // Act
        var response = await _client.PostAsJsonAsync("/api/holds", command);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var hold = await response.Content.ReadFromJsonAsync<SeatHoldDto>();
        Assert.NotNull(hold);
        Assert.Equal(concert.ConcertId, hold.ConcertId);
        Assert.Equal(customer.Id, hold.CustomerId);
        Assert.Equal("Active", hold.Status);
        Assert.Single(hold.SeatIds);
        Assert.Equal(concert.SeatIds[0], hold.SeatIds[0]);
    }

    [Fact]
    public async Task HoldSeats_WhenSeatAlreadyHeld_Returns409ConflictProblemDetails()
    {
        // Arrange
        var concert = await _factory.SeedConcertWithSeatsAsync(rowsCount: 1, seatsPerRow: 2);
        var customer1 = await _factory.SeedCustomerAsync("primero@ejemplo.com");
        var customer2 = await _factory.SeedCustomerAsync("segundo@ejemplo.com");

        var firstHoldResponse = await _client.PostAsJsonAsync(
            "/api/holds",
            new HoldSeatsCommand(concert.ConcertId, customer1.Id, [concert.SeatIds[0]]));
        Assert.Equal(HttpStatusCode.Created, firstHoldResponse.StatusCode);

        // Act
        var conflictResponse = await _client.PostAsJsonAsync(
            "/api/holds",
            new HoldSeatsCommand(concert.ConcertId, customer2.Id, [concert.SeatIds[0]]));

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, conflictResponse.StatusCode);
        var problem = await conflictResponse.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal(409, problem.Status);
        Assert.True(problem.Extensions.TryGetValue("code", out var code));
        Assert.False(string.IsNullOrWhiteSpace(code?.ToString()));
    }

    [Fact]
    public async Task PurchaseFlow_EndToEnd_CreatesOrderPaysEmitsQrTicketsAndMarksSeatsSold()
    {
        // Arrange
        var concert = await _factory.SeedConcertWithSeatsAsync(rowsCount: 1, seatsPerRow: 3, priceAmount: 120m);

        var registerResponse = await _client.PostAsJsonAsync(
            "/api/customers",
            new RegisterCustomerCommand("Elena", "Gómez", "elena@ejemplo.com", "+525500001111"));
        Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);
        var customerId = (await registerResponse.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var selectedSeatIds = new[] { concert.SeatIds[0], concert.SeatIds[1] };
        var holdResponse = await _client.PostAsJsonAsync(
            "/api/holds",
            new HoldSeatsCommand(concert.ConcertId, customerId, selectedSeatIds));
        Assert.Equal(HttpStatusCode.Created, holdResponse.StatusCode);
        var hold = await holdResponse.Content.ReadFromJsonAsync<SeatHoldDto>();
        Assert.NotNull(hold);

        // Act 1: Crear orden
        var createOrderResponse = await _client.PostAsJsonAsync(
            "/api/orders",
            new CreateOrderFromHoldCommand(hold.Id));
        Assert.Equal(HttpStatusCode.Created, createOrderResponse.StatusCode);
        var createdOrder = await createOrderResponse.Content.ReadFromJsonAsync<OrderDto>();
        Assert.NotNull(createdOrder);
        Assert.Equal("PendingPayment", createdOrder.Status);
        Assert.Equal(240m, createdOrder.TotalAmount);
        Assert.Equal(2, createdOrder.Items.Count);

        // Act 2: Pagar orden
        var payResponse = await _client.PostAsJsonAsync(
            $"/api/orders/{createdOrder.Id}/pay",
            new PayOrderRequest("tok_visa_dev"));
        Assert.Equal(HttpStatusCode.OK, payResponse.StatusCode);
        var paidOrder = await payResponse.Content.ReadFromJsonAsync<OrderDto>();
        Assert.NotNull(paidOrder);
        Assert.Equal("Paid", paidOrder.Status);

        // Assert: Consultar orden, boletos QR y estado final de asientos
        var fetchedOrder = await _client.GetFromJsonAsync<OrderDto>($"/api/orders/{createdOrder.Id}");
        Assert.NotNull(fetchedOrder);
        Assert.Equal("Paid", fetchedOrder.Status);

        var tickets = await _client.GetFromJsonAsync<IReadOnlyList<TicketDto>>($"/api/customers/{customerId}/tickets");
        Assert.NotNull(tickets);
        Assert.Equal(2, tickets.Count);
        Assert.All(tickets, ticket =>
        {
            Assert.Equal("Issued", ticket.Status);
            Assert.False(string.IsNullOrWhiteSpace(ticket.SerialNumber));
            Assert.False(string.IsNullOrWhiteSpace(ticket.QrCodePayload));
        });

        var seats = await _client.GetFromJsonAsync<IReadOnlyList<SeatDto>>($"/api/concerts/{concert.ConcertId}/seats");
        Assert.NotNull(seats);
        Assert.Equal("Sold", seats.Single(s => s.Id == concert.SeatIds[0]).Status);
        Assert.Equal("Sold", seats.Single(s => s.Id == concert.SeatIds[1]).Status);
        Assert.Equal("Available", seats.Single(s => s.Id == concert.SeatIds[2]).Status);
    }

    [Fact]
    public async Task ReleaseExpiredHolds_WhenExpiredHoldExists_ReleasesSeatsAndReturnsCount()
    {
        // Arrange
        var concert = await _factory.SeedConcertWithSeatsAsync(rowsCount: 1, seatsPerRow: 2);
        var customer = await _factory.SeedCustomerAsync("expired@ejemplo.com");
        await _factory.SeedExpiredHoldAsync(concert.ConcertId, customer.Id, [concert.SeatIds[0]]);

        // Act
        var response = await _client.PostAsync("/api/holds/release-expired", null);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, body.GetProperty("releasedCount").GetInt32());

        var seats = await _client.GetFromJsonAsync<IReadOnlyList<SeatDto>>($"/api/concerts/{concert.ConcertId}/seats");
        Assert.NotNull(seats);
        Assert.All(seats, seat => Assert.Equal("Available", seat.Status));
    }
}
