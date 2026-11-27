using Bunit;
using UI.Client.Components;
using UI.Client.Contracts;

namespace UI.UnitTests.Components;

public sealed class InteractiveSeatMapTests : BunitContext
{
    [Fact]
    public void Render_WithSeatsOfDifferentStatuses_AppliesExpectedCssAndDisabledState()
    {
        // Arrange
        var concertId = Guid.NewGuid();
        var tierId = Guid.NewGuid();
        var availableSeatId = Guid.NewGuid();
        var selectedSeatId = Guid.NewGuid();
        var heldSeatId = Guid.NewGuid();
        var soldSeatId = Guid.NewGuid();

        var tiers = new List<TicketTierDto>
        {
            new(tierId, "VIP", 180m, "USD", 4, 2)
        };

        var seats = new List<SeatDto>
        {
            new(availableSeatId, concertId, tierId, "VIP - Fila A - Asiento 1", 180m, "USD", "Available"),
            new(selectedSeatId, concertId, tierId, "VIP - Fila A - Asiento 2", 180m, "USD", "Available"),
            new(heldSeatId, concertId, tierId, "VIP - Fila A - Asiento 3", 180m, "USD", "Held"),
            new(soldSeatId, concertId, tierId, "VIP - Fila A - Asiento 4", 180m, "USD", "Sold")
        };

        // Act
        var cut = Render<InteractiveSeatMap>(p => p
            .Add(x => x.Seats, seats)
            .Add(x => x.Tiers, tiers)
            .Add(x => x.SelectedSeatIds, new[] { selectedSeatId }));

        // Assert
        var buttons = cut.FindAll("button.seat-btn");
        Assert.Equal(4, buttons.Count);
        Assert.Contains("seat-available", buttons[0].ClassName);
        Assert.False(buttons[0].HasAttribute("disabled"));

        Assert.Contains("seat-selected", buttons[1].ClassName);
        Assert.False(buttons[1].HasAttribute("disabled"));

        Assert.Contains("seat-held", buttons[2].ClassName);
        Assert.True(buttons[2].HasAttribute("disabled"));

        Assert.Contains("seat-sold", buttons[3].ClassName);
        Assert.True(buttons[3].HasAttribute("disabled"));
    }

    [Fact]
    public void ClickAvailableSeat_InvokesOnSeatToggledWithSeatId()
    {
        // Arrange
        var concertId = Guid.NewGuid();
        var tierId = Guid.NewGuid();
        var seatId = Guid.NewGuid();
        Guid? toggledSeatId = null;

        var tiers = new List<TicketTierDto> { new(tierId, "Platea", 110m, "USD", 1, 1) };
        var seats = new List<SeatDto>
        {
            new(seatId, concertId, tierId, "Platea - Fila A - Asiento 1", 110m, "USD", "Available")
        };

        var cut = Render<InteractiveSeatMap>(p => p
            .Add(x => x.Seats, seats)
            .Add(x => x.Tiers, tiers)
            .Add(x => x.OnSeatToggled, id => toggledSeatId = id));

        // Act
        cut.Find("button.seat-btn").Click();

        // Assert
        Assert.Equal(seatId, toggledSeatId);
    }
}
