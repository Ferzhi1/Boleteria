using Bunit;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using UI.Client.Contracts;
using UI.Client.Pages;
using UI.Client.Services;

namespace UI.UnitTests.Pages;

public sealed class ConcertCatalogTests : BunitContext
{
    [Fact]
    public void OnInitialized_WhenConcertsAvailable_RendersConcertCards()
    {
        // Arrange
        var apiClient = Substitute.For<IConcertTicketingApiClient>();
        var concerts = new List<ConcertDto>
        {
            new(
                Guid.NewGuid(),
                "Neon Horizon Tour",
                "Aurora Pulse",
                "Producción 360",
                DateTime.UtcNow.AddDays(15),
                Guid.NewGuid(),
                "OnSale",
                [new TicketTierDto(Guid.NewGuid(), "VIP", 180m, "USD", 10, 8)])
        };

        apiClient.GetUpcomingConcertsAsync(null, null, Arg.Any<CancellationToken>())
            .Returns(concerts);
        Services.AddSingleton(apiClient);

        // Act
        var cut = Render<ConcertCatalog>();

        // Assert
        var card = cut.Find(".concert-card");
        Assert.Contains("Neon Horizon Tour", card.TextContent);
        Assert.Contains("Aurora Pulse", card.TextContent);
        Assert.Contains("VIP (8/10)", card.TextContent);
    }

    [Fact]
    public void SearchButton_WithArtistAndSearchFilters_CallsApiClientWithTrimmedFilters()
    {
        // Arrange
        var apiClient = Substitute.For<IConcertTicketingApiClient>();
        apiClient.GetUpcomingConcertsAsync(Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns([]);
        Services.AddSingleton(apiClient);

        var cut = Render<ConcertCatalog>();

        // Act
        cut.Find("#searchFilter").Input("Sinfonía");
        cut.Find("#artistFilter").Input("Los Ecos");
        cut.FindAll("button").First(b => b.TextContent.Contains("Buscar")).Click();

        // Assert
        apiClient.Received(1).GetUpcomingConcertsAsync("Los Ecos", "Sinfonía", Arg.Any<CancellationToken>());
    }

    [Fact]
    public void OnInitialized_WhenApiThrowsApiException_DisplaysErrorAlert()
    {
        // Arrange
        var apiClient = Substitute.For<IConcertTicketingApiClient>();
        apiClient.GetUpcomingConcertsAsync(Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new ApiException(500, "Error", "Servicio no disponible."));
        Services.AddSingleton(apiClient);

        // Act
        var cut = Render<ConcertCatalog>();

        // Assert
        var alert = cut.Find("[role='alert']");
        Assert.Contains("Servicio no disponible.", alert.TextContent);
    }
}
