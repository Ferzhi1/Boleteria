using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Application.Identity.Commands.RegisterCustomer;
using Application.Identity.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace Api.IntegrationTests.Identity;

public sealed class IdentityEndpointsTests : IAsyncLifetime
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
    public async Task RegisterCustomer_WithValidPayload_Returns201CreatedWithLocation()
    {
        // Arrange
        var command = new RegisterCustomerCommand(
            FirstName: "Lucía",
            LastName: "Mendoza",
            Email: "lucia.mendoza@ejemplo.com",
            PhoneNumber: "+525598765432");

        // Act
        var response = await _client.PostAsJsonAsync("/api/customers", command);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var customerId = body.GetProperty("id").GetGuid();
        Assert.NotEqual(Guid.Empty, customerId);
        Assert.Contains($"/api/customers/{customerId}", response.Headers.Location!.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RegisterCustomer_WithDuplicateEmail_Returns409WithDuplicateCustomerEmailCode()
    {
        // Arrange
        var first = new RegisterCustomerCommand("Carlos", "Ruiz", "duplicado@ejemplo.com", "5551112222");
        var duplicate = new RegisterCustomerCommand("Otro", "Nombre", "DUPLICADO@ejemplo.com", "5553334444");

        var firstResponse = await _client.PostAsJsonAsync("/api/customers", first);
        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);

        // Act
        var duplicateResponse = await _client.PostAsJsonAsync("/api/customers", duplicate);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, duplicateResponse.StatusCode);
        var problem = await duplicateResponse.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal(409, problem.Status);
        Assert.True(problem.Extensions.TryGetValue("code", out var codeObj));
        Assert.Equal("duplicate_customer_email", codeObj?.ToString());
    }

    [Fact]
    public async Task RegisterCustomer_WithInvalidPayload_Returns400ValidationProblem()
    {
        // Arrange
        var invalid = new RegisterCustomerCommand("", "", "correo-invalido", "");

        // Act
        var response = await _client.PostAsJsonAsync("/api/customers", invalid);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.True(problem.Errors.ContainsKey("FirstName"));
        Assert.True(problem.Errors.ContainsKey("LastName"));
        Assert.True(problem.Errors.ContainsKey("Email"));
    }

    [Fact]
    public async Task GetCustomerProfile_WhenCustomerExists_Returns200WithProfile()
    {
        // Arrange
        var seededCustomer = await _factory.SeedCustomerAsync("perfil@ejemplo.com");

        // Act
        var response = await _client.GetAsync($"/api/customers/{seededCustomer.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var dto = await response.Content.ReadFromJsonAsync<CustomerDto>();
        Assert.NotNull(dto);
        Assert.Equal(seededCustomer.Id, dto.Id);
        Assert.Equal("perfil@ejemplo.com", dto.Email);
        Assert.Equal("Ana Pérez", dto.FullName);
        Assert.True(dto.IsActive);
    }

    [Fact]
    public async Task GetCustomerProfile_WhenCustomerDoesNotExist_Returns404ProblemDetails()
    {
        // Arrange
        var missingId = Guid.NewGuid();

        // Act
        var response = await _client.GetAsync($"/api/customers/{missingId}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal(404, problem.Status);
    }
}
