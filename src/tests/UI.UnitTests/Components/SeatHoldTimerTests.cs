using Bunit;
using Microsoft.Extensions.DependencyInjection;
using UI.Client.Components;
using UI.Client.Contracts;
using UI.Client.Services;

namespace UI.UnitTests.Components;

public sealed class SeatHoldTimerTests : BunitContext
{
    [Fact]
    public void Render_WithActiveHold_DisplaysCountdownAndNavigatesToCheckoutOnClick()
    {
        // Arrange
        var state = new BookingStateContainer();
        state.SetActiveHold(new SeatHoldDto(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            [Guid.NewGuid(), Guid.NewGuid()],
            DateTime.UtcNow.AddMinutes(5),
            "Active"));

        Services.AddSingleton(state);
        var nav = Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>();

        // Act
        var cut = Render<SeatHoldTimer>();

        // Assert
        var banner = cut.Find(".hold-timer-banner");
        Assert.Contains("Reserva activa", banner.TextContent);
        Assert.Contains("2 asiento(s) bloqueado(s)", banner.TextContent);
        Assert.Matches(@"\d{2}:\d{2}", cut.Find(".hold-timer-banner .font-monospace").TextContent);

        banner.QuerySelector("button")!.Click();
        Assert.EndsWith("/checkout", nav.Uri);
    }

    [Fact]
    public void Render_WhenHoldAlreadyExpired_ClearsHoldAndDisplaysExpiredAlert()
    {
        // Arrange
        var state = new BookingStateContainer();
        state.SetActiveHold(new SeatHoldDto(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            [Guid.NewGuid()],
            DateTime.UtcNow.AddSeconds(-5),
            "Active"));

        Services.AddSingleton(state);

        // Act
        var cut = Render<SeatHoldTimer>();

        // Assert
        Assert.Null(state.ActiveHold);
        var alert = cut.Find("[role='alert']");
        Assert.Contains("expiró", alert.TextContent);
    }
}
