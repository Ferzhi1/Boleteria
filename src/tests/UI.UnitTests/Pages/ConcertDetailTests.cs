using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using UI.Client.Contracts;
using UI.Client.Pages;
using UI.Client.Services;

namespace UI.UnitTests.Pages;

public sealed class ConcertDetailTests : BunitContext
{
    [Fact]
    public void Render_WhenInteractive_LoadsSeatsConnectsHubAndReactsToRealtimeSeatEvents()
    {
        // Arrange
        var concertId = Guid.NewGuid();
        var tierId = Guid.NewGuid();
        var seat1Id = Guid.NewGuid();
        var seat2Id = Guid.NewGuid();

        var concert = new ConcertDto(
            concertId,
            "Neon Horizon",
            "Aurora Pulse",
            "Show en vivo",
            DateTime.UtcNow.AddDays(20),
            Guid.NewGuid(),
            "OnSale",
            [new TicketTierDto(tierId, "VIP", 180m, "USD", 2, 2)]);

        var initialSeats = new List<SeatDto>
        {
            new(seat1Id, concertId, tierId, "VIP - Fila A - Asiento 1", 180m, "USD", "Available"),
            new(seat2Id, concertId, tierId, "VIP - Fila A - Asiento 2", 180m, "USD", "Available")
        };

        var apiClient = Substitute.For<IConcertTicketingApiClient>();
        apiClient.GetConcertByIdAsync(concertId, Arg.Any<CancellationToken>()).Returns(concert);
        apiClient.GetConcertSeatsAsync(concertId, Arg.Any<CancellationToken>()).Returns(initialSeats);

        var hubClient = Substitute.For<ISeatHubClient>();
        var bookingState = new BookingStateContainer();

        Services.AddSingleton(apiClient);
        Services.AddSingleton(hubClient);
        Services.AddSingleton(bookingState);
        SetRendererInfo(new RendererInfo("WebAssembly", isInteractive: true));

        // Act
        var cut = Render<ConcertDetail>(p => p.Add(x => x.ConcertId, concertId));

        // Assert initial render & SignalR connection
        cut.WaitForAssertion(() =>
            hubClient.Received(1).ConnectToConcertAsync(concertId, Arg.Any<CancellationToken>()));
        Assert.Contains("seat-available", cut.FindAll("button.seat-btn")[0].ClassName);

        // Act: SeatHeld arrives over SignalR
        var holdId = Guid.NewGuid();
        hubClient.OnSeatHeld += Raise.Event<Func<SeatHeldNotification, Task>>(
            new SeatHeldNotification(concertId, holdId, [seat1Id], DateTime.UtcNow.AddMinutes(10)));

        cut.WaitForAssertion(() =>
        {
            var seat1Btn = cut.FindAll("button.seat-btn")[0];
            Assert.Contains("seat-held", seat1Btn.ClassName);
            Assert.True(seat1Btn.HasAttribute("disabled"));
        });

        // Act: SeatReleased arrives over SignalR
        hubClient.OnSeatReleased += Raise.Event<Func<SeatReleasedNotification, Task>>(
            new SeatReleasedNotification(concertId, holdId, [seat1Id]));

        cut.WaitForAssertion(() =>
        {
            var seat1Btn = cut.FindAll("button.seat-btn")[0];
            Assert.Contains("seat-available", seat1Btn.ClassName);
            Assert.False(seat1Btn.HasAttribute("disabled"));
        });

        // Act: SeatSold arrives over SignalR
        hubClient.OnSeatSold += Raise.Event<Func<SeatSoldNotification, Task>>(
            new SeatSoldNotification(concertId, holdId, [seat2Id]));

        cut.WaitForAssertion(() =>
        {
            var seat2Btn = cut.FindAll("button.seat-btn")[1];
            Assert.Contains("seat-sold", seat2Btn.ClassName);
            Assert.True(seat2Btn.HasAttribute("disabled"));
        });
    }

    [Fact]
    public void SignalRReconnected_WhenFired_ResynchronizesSeatsFromApi()
    {
        // Arrange
        var concertId = Guid.NewGuid();
        var tierId = Guid.NewGuid();
        var seatId = Guid.NewGuid();

        var concert = new ConcertDto(
            concertId,
            "Sinfonía",
            "Los Ecos",
            "Acústico",
            DateTime.UtcNow.AddDays(30),
            Guid.NewGuid(),
            "OnSale",
            [new TicketTierDto(tierId, "Platea", 100m, "USD", 1, 1)]);

        var initialSeats = new List<SeatDto>
        {
            new(seatId, concertId, tierId, "Platea - Fila A - Asiento 1", 100m, "USD", "Available")
        };
        var refreshedSeats = new List<SeatDto>
        {
            new(seatId, concertId, tierId, "Platea - Fila A - Asiento 1", 100m, "USD", "Sold")
        };

        var apiClient = Substitute.For<IConcertTicketingApiClient>();
        apiClient.GetConcertByIdAsync(concertId, Arg.Any<CancellationToken>()).Returns(concert);
        apiClient.GetConcertSeatsAsync(concertId, Arg.Any<CancellationToken>())
            .Returns(initialSeats, refreshedSeats);

        var hubClient = Substitute.For<ISeatHubClient>();
        Services.AddSingleton(apiClient);
        Services.AddSingleton(hubClient);
        Services.AddSingleton(new BookingStateContainer());
        SetRendererInfo(new RendererInfo("WebAssembly", isInteractive: true));

        var cut = Render<ConcertDetail>(p => p.Add(x => x.ConcertId, concertId));
        cut.WaitForAssertion(() =>
            hubClient.Received(1).ConnectToConcertAsync(concertId, Arg.Any<CancellationToken>()));
        Assert.Contains("seat-available", cut.Find("button.seat-btn").ClassName);

        // Act
        hubClient.OnReconnected += Raise.Event<Func<Task>>();

        // Assert
        cut.WaitForAssertion(() =>
        {
            apiClient.Received(2).GetConcertSeatsAsync(concertId, Arg.Any<CancellationToken>());
            Assert.Contains("seat-sold", cut.Find("button.seat-btn").ClassName);
        });
    }
}
