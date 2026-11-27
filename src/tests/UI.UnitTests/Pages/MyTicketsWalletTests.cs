using Bunit;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using UI.Client.Contracts;
using UI.Client.Pages;
using UI.Client.Services;

namespace UI.UnitTests.Pages;

public sealed class MyTicketsWalletTests : BunitContext
{
    [Fact]
    public void OnInitialized_WhenCustomerIsActive_LoadsAndRendersTicketsWithSerialAndQrPayload()
    {
        // Arrange
        var customerId = Guid.NewGuid();
        var state = new BookingStateContainer();
        state.SetCustomer(new CustomerDto(customerId, "Ana", "Gómez", "Ana Gómez", "ana@ejemplo.com", "555", true));

        var tickets = new List<TicketDto>
        {
            new(
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid(),
                "TCK-2026-0001",
                "VIP - Fila A - Asiento 1",
                180m,
                "USD",
                "QR-SIGNED-PAYLOAD-ABC123",
                "Issued")
        };

        var apiClient = Substitute.For<IConcertTicketingApiClient>();
        apiClient.GetCustomerTicketsAsync(customerId, Arg.Any<CancellationToken>()).Returns(tickets);

        Services.AddSingleton(apiClient);
        Services.AddSingleton(state);

        // Act
        var cut = Render<MyTicketsWallet>();

        // Assert
        var card = cut.Find(".ticket-card");
        Assert.Contains("TCK-2026-0001", card.TextContent);
        Assert.Contains("VIP - Fila A - Asiento 1", card.TextContent);
        Assert.Contains("QR-SIGNED-PAYLOAD-ABC123", card.TextContent);
        Assert.Equal(25, cut.FindAll(".qr-cell").Count);
    }

    [Fact]
    public void SearchTickets_WithInvalidGuid_ShowsValidationErrorWithoutCallingApi()
    {
        // Arrange
        var apiClient = Substitute.For<IConcertTicketingApiClient>();
        Services.AddSingleton(apiClient);
        Services.AddSingleton(new BookingStateContainer());

        var cut = Render<MyTicketsWallet>();

        // Act
        cut.Find("#customerIdInput").Change("no-es-guid");
        cut.FindAll("button").First(b => b.TextContent.Contains("Buscar boletos")).Click();

        // Assert
        var alert = cut.Find("[role='alert']");
        Assert.Contains("GUID", alert.TextContent);
        apiClient.DidNotReceiveWithAnyArgs().GetCustomerTicketsAsync(default, default);
    }
}
