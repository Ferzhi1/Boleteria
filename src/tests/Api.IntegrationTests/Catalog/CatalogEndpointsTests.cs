using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Application.Catalog.Commands.CreateConcert;
using Application.Catalog.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace Api.IntegrationTests.Catalog;

public sealed class CatalogEndpointsTests : IAsyncLifetime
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
    public async Task GetUpcomingConcerts_WithPublishedConcerts_ReturnsOkWithUpcomingList()
    {
        // Arrange
        await _factory.SeedConcertWithSeatsAsync(title: "Neon Night", artistName: "Aurora Pulse", publish: true, openSales: true);
        await _factory.SeedConcertWithSeatsAsync(title: "Draft Hidden", artistName: "Hidden Band", publish: false, openSales: false);

        // Act
        var response = await _client.GetAsync("/api/concerts");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var concerts = await response.Content.ReadFromJsonAsync<IReadOnlyList<ConcertDto>>();
        Assert.NotNull(concerts);
        var single = Assert.Single(concerts);
        Assert.Equal("Neon Night", single.Title);
        Assert.Equal("Aurora Pulse", single.ArtistName);
    }

    [Fact]
    public async Task GetUpcomingConcerts_WithArtistAndSearchFilters_FiltersMatchingConcerts()
    {
        // Arrange
        await _factory.SeedConcertWithSeatsAsync(
            title: "Neon Horizon",
            artistName: "Aurora Pulse",
            description: "Producción 360 audiovisual");
        await _factory.SeedConcertWithSeatsAsync(
            title: "Sinfonía Eléctrica",
            artistName: "Los Ecos del Sur",
            description: "Acústico sinfónico");

        // Act
        var byArtist = await _client.GetFromJsonAsync<IReadOnlyList<ConcertDto>>("/api/concerts?artist=aurora");
        var bySearch = await _client.GetFromJsonAsync<IReadOnlyList<ConcertDto>>("/api/concerts?search=sinf%C3%B3nico");

        // Assert
        Assert.NotNull(byArtist);
        Assert.Single(byArtist);
        Assert.Equal("Aurora Pulse", byArtist[0].ArtistName);

        Assert.NotNull(bySearch);
        Assert.Single(bySearch);
        Assert.Equal("Sinfonía Eléctrica", bySearch[0].Title);
    }

    [Fact]
    public async Task GetConcertById_WhenConcertExists_Returns200WithDetails()
    {
        // Arrange
        var seeded = await _factory.SeedConcertWithSeatsAsync(title: "Concierto Central", artistName: "Voz Norte");

        // Act
        var response = await _client.GetAsync($"/api/concerts/{seeded.ConcertId}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var dto = await response.Content.ReadFromJsonAsync<ConcertDto>();
        Assert.NotNull(dto);
        Assert.Equal(seeded.ConcertId, dto.Id);
        Assert.Equal("Concierto Central", dto.Title);
        Assert.Single(dto.TicketTiers);
    }

    [Fact]
    public async Task GetConcertById_WhenConcertDoesNotExist_Returns404ProblemDetails()
    {
        // Arrange
        var missingId = Guid.NewGuid();

        // Act
        var response = await _client.GetAsync($"/api/concerts/{missingId}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal(404, problem.Status);
        Assert.Equal("Recurso no encontrado", problem.Title);
    }

    [Fact]
    public async Task CreateConcert_WithValidPayload_Returns201CreatedWithId()
    {
        // Arrange
        var venue = await _factory.SeedVenueAsync();
        var command = new CreateConcertCommand(
            Title: "Festival Solaris",
            ArtistName: "Solaris Collective",
            Description: "Edición especial de verano",
            EventDateUtc: DateTime.UtcNow.AddDays(25),
            VenueId: venue.Id,
            Tiers: [new CreateConcertTierRequest("VIP", 180m, "USD", 50)]);

        // Act
        var response = await _client.PostAsJsonAsync("/api/concerts", command);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var createdId = body.GetProperty("id").GetGuid();
        Assert.NotEqual(Guid.Empty, createdId);
        Assert.Contains($"/api/concerts/{createdId}", response.Headers.Location!.ToString(), StringComparison.OrdinalIgnoreCase);

        var fetched = await _client.GetFromJsonAsync<ConcertDto>($"/api/concerts/{createdId}");
        Assert.NotNull(fetched);
        Assert.Equal("Festival Solaris", fetched.Title);
        Assert.Equal("Draft", fetched.Status);
    }

    [Fact]
    public async Task CreateConcert_WithInvalidPayload_Returns400ValidationProblemWithErrors()
    {
        // Arrange
        var invalidCommand = new CreateConcertCommand(
            Title: string.Empty,
            ArtistName: string.Empty,
            Description: "Sin título ni tiers",
            EventDateUtc: DateTime.UtcNow.AddDays(10),
            VenueId: Guid.Empty,
            Tiers: []);

        // Act
        var response = await _client.PostAsJsonAsync("/api/concerts", invalidCommand);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal(400, problem.Status);
        Assert.True(problem.Errors.ContainsKey("Title"));
        Assert.True(problem.Errors.ContainsKey("ArtistName"));
        Assert.True(problem.Errors.ContainsKey("VenueId"));
        Assert.True(problem.Errors.ContainsKey("Tiers"));
    }

    [Fact]
    public async Task PublishConcert_WhenDraftConcertExists_Returns204AndUpdatesStatusToPublished()
    {
        // Arrange
        var seeded = await _factory.SeedConcertWithSeatsAsync(publish: false, openSales: false);

        // Act
        var response = await _client.PostAsync($"/api/concerts/{seeded.ConcertId}/publish", null);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var concert = await _client.GetFromJsonAsync<ConcertDto>($"/api/concerts/{seeded.ConcertId}");
        Assert.NotNull(concert);
        Assert.Equal("Published", concert.Status);
    }
}
