using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using UI.Client.Contracts;
using UI.Client.Services;

namespace UI.UnitTests.Services;

public sealed class ConcertTicketingApiClientTests
{
    [Fact]
    public async Task GetUpcomingConcertsAsync_WithArtistAndSearch_SendsEncodedQueryAndReturnsConcerts()
    {
        // Arrange
        Uri? capturedUri = null;
        var expected = new[]
        {
            new ConcertDto(
                Guid.NewGuid(),
                "Neon Tour",
                "Aurora Pulse",
                "Show",
                DateTime.UtcNow.AddDays(10),
                Guid.NewGuid(),
                "OnSale",
                [])
        };

        var handler = new StubHttpMessageHandler((request, _) =>
        {
            capturedUri = request.RequestUri;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(expected)
            });
        });

        var client = CreateApiClient(handler);

        // Act
        var result = await client.GetUpcomingConcertsAsync(artist: "Aurora Pulse", search: "Neon");

        // Assert
        Assert.NotNull(capturedUri);
        Assert.Equal("/api/concerts?artist=Aurora%20Pulse&search=Neon", capturedUri!.PathAndQuery);
        var single = Assert.Single(result);
        Assert.Equal("Neon Tour", single.Title);
    }

    [Fact]
    public async Task HoldSeatsAsync_WhenServerReturns409ProblemDetails_ThrowsApiExceptionWithErrorCode()
    {
        // Arrange
        const string problemJson = """
        {
          "title": "Conflicto de regla de negocio",
          "status": 409,
          "detail": "El asiento ya está reservado.",
          "code": "seat_already_held"
        }
        """;

        var handler = new StubHttpMessageHandler((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.Conflict)
            {
                Content = new StringContent(problemJson, Encoding.UTF8, "application/problem+json")
            }));

        var client = CreateApiClient(handler);

        // Act
        var ex = await Assert.ThrowsAsync<ApiException>(() =>
            client.HoldSeatsAsync(Guid.NewGuid(), Guid.NewGuid(), [Guid.NewGuid()]));

        // Assert
        Assert.Equal(409, ex.StatusCode);
        Assert.Equal("Conflicto de regla de negocio", ex.Title);
        Assert.Equal("El asiento ya está reservado.", ex.Detail);
        Assert.Equal("seat_already_held", ex.ErrorCode);
    }

    [Fact]
    public async Task RegisterCustomerAsync_WhenServerReturns400ValidationProblem_ThrowsApiExceptionWithErrors()
    {
        // Arrange
        const string validationJson = """
        {
          "title": "Error de validación",
          "status": 400,
          "detail": "Se produjeron uno o más errores de validación.",
          "errors": {
            "Email": ["Ingresa un correo válido."],
            "FirstName": ["El nombre es obligatorio."]
          }
        }
        """;

        var handler = new StubHttpMessageHandler((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.BadRequest)
            {
                Content = new StringContent(validationJson, Encoding.UTF8, "application/problem+json")
            }));

        var client = CreateApiClient(handler);
        var model = new RegisterCustomerModel { FirstName = "", LastName = "López", Email = "bad" };

        // Act
        var ex = await Assert.ThrowsAsync<ApiException>(() => client.RegisterCustomerAsync(model));

        // Assert
        Assert.Equal(400, ex.StatusCode);
        Assert.Equal("Error de validación", ex.Title);
        Assert.Equal(["Ingresa un correo válido."], ex.Errors["Email"]);
        Assert.Equal(["El nombre es obligatorio."], ex.Errors["FirstName"]);
    }

    [Fact]
    public async Task GetConcertByIdAsync_WhenServerReturns404ProblemDetails_ThrowsApiExceptionWith404()
    {
        // Arrange
        const string notFoundJson = """
        {
          "title": "Recurso no encontrado",
          "status": 404,
          "detail": "No se encontró el concierto solicitado."
        }
        """;

        var handler = new StubHttpMessageHandler((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound)
            {
                Content = new StringContent(notFoundJson, Encoding.UTF8, "application/problem+json")
            }));

        var client = CreateApiClient(handler);

        // Act
        var ex = await Assert.ThrowsAsync<ApiException>(() => client.GetConcertByIdAsync(Guid.NewGuid()));

        // Assert
        Assert.Equal(404, ex.StatusCode);
        Assert.Equal("Recurso no encontrado", ex.Title);
        Assert.Equal("No se encontró el concierto solicitado.", ex.Detail);
    }

    [Fact]
    public async Task RegisterCustomerAsync_WhenSuccessful_ReturnsCreatedCustomerId()
    {
        // Arrange
        var createdId = Guid.NewGuid();
        var handler = new StubHttpMessageHandler((request, _) =>
        {
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal("/api/customers", request.RequestUri!.PathAndQuery);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Created)
            {
                Content = JsonContent.Create(new { id = createdId })
            });
        });

        var client = CreateApiClient(handler);

        // Act
        var result = await client.RegisterCustomerAsync(new RegisterCustomerModel
        {
            FirstName = "María",
            LastName = "Sánchez",
            Email = "maria@ejemplo.com",
            PhoneNumber = "555"
        });

        // Assert
        Assert.Equal(createdId, result);
    }

    private static ConcertTicketingApiClient CreateApiClient(HttpMessageHandler handler)
    {
        var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://localhost:5264/")
        };
        return new ConcertTicketingApiClient(httpClient);
    }

    private sealed class StubHttpMessageHandler(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => responder(request, cancellationToken);
    }
}
