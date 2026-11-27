using System.Net.Http.Json;
using System.Text.Json;
using UI.Client.Contracts;

namespace UI.Client.Services;

/// <summary>
/// Cliente HTTP tipado para consumir la Web API de ConcertTicketing y traducir respuestas ProblemDetails.
/// </summary>
public sealed class ConcertTicketingApiClient(HttpClient httpClient) : IConcertTicketingApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<IReadOnlyList<ConcertDto>> GetUpcomingConcertsAsync(
        string? artist = null,
        string? search = null,
        CancellationToken ct = default)
    {
        var queryParams = new List<string>();
        if (!string.IsNullOrWhiteSpace(artist))
        {
            queryParams.Add($"artist={Uri.EscapeDataString(artist.Trim())}");
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            queryParams.Add($"search={Uri.EscapeDataString(search.Trim())}");
        }

        var url = queryParams.Count > 0
            ? $"api/concerts?{string.Join('&', queryParams)}"
            : "api/concerts";

        using var response = await httpClient.GetAsync(url, ct);
        return await ReadJsonOrThrowAsync<IReadOnlyList<ConcertDto>>(response, ct) ?? [];
    }

    public async Task<ConcertDto> GetConcertByIdAsync(Guid concertId, CancellationToken ct = default)
    {
        using var response = await httpClient.GetAsync($"api/concerts/{concertId}", ct);
        return await ReadJsonOrThrowAsync<ConcertDto>(response, ct);
    }

    public async Task<IReadOnlyList<SeatDto>> GetConcertSeatsAsync(Guid concertId, CancellationToken ct = default)
    {
        using var response = await httpClient.GetAsync($"api/concerts/{concertId}/seats", ct);
        return await ReadJsonOrThrowAsync<IReadOnlyList<SeatDto>>(response, ct) ?? [];
    }

    public async Task<SeatHoldDto> HoldSeatsAsync(
        Guid concertId,
        Guid customerId,
        IReadOnlyList<Guid> seatIds,
        CancellationToken ct = default)
    {
        var payload = new HoldSeatsRequestModel(concertId, customerId, seatIds);
        using var response = await httpClient.PostAsJsonAsync("api/holds", payload, JsonOptions, ct);
        return await ReadJsonOrThrowAsync<SeatHoldDto>(response, ct);
    }

    public async Task<OrderDto> CreateOrderFromHoldAsync(Guid seatHoldId, CancellationToken ct = default)
    {
        using var response = await httpClient.PostAsJsonAsync("api/orders", new { seatHoldId }, JsonOptions, ct);
        return await ReadJsonOrThrowAsync<OrderDto>(response, ct);
    }

    public async Task<OrderDto> PayOrderAsync(Guid orderId, string paymentMethodToken, CancellationToken ct = default)
    {
        using var response = await httpClient.PostAsJsonAsync(
            $"api/orders/{orderId}/pay",
            new { paymentMethodToken },
            JsonOptions,
            ct);
        return await ReadJsonOrThrowAsync<OrderDto>(response, ct);
    }

    public async Task<OrderDto> GetOrderDetailsAsync(Guid orderId, CancellationToken ct = default)
    {
        using var response = await httpClient.GetAsync($"api/orders/{orderId}", ct);
        return await ReadJsonOrThrowAsync<OrderDto>(response, ct);
    }

    public async Task<Guid> RegisterCustomerAsync(RegisterCustomerModel model, CancellationToken ct = default)
    {
        using var response = await httpClient.PostAsJsonAsync("api/customers", model, JsonOptions, ct);
        var created = await ReadJsonOrThrowAsync<CreatedIdResponse>(response, ct);
        return created.Id;
    }

    public async Task<CustomerDto> GetCustomerProfileAsync(Guid customerId, CancellationToken ct = default)
    {
        using var response = await httpClient.GetAsync($"api/customers/{customerId}", ct);
        return await ReadJsonOrThrowAsync<CustomerDto>(response, ct);
    }

    public async Task<IReadOnlyList<TicketDto>> GetCustomerTicketsAsync(Guid customerId, CancellationToken ct = default)
    {
        using var response = await httpClient.GetAsync($"api/customers/{customerId}/tickets", ct);
        return await ReadJsonOrThrowAsync<IReadOnlyList<TicketDto>>(response, ct) ?? [];
    }

    private static async Task<T> ReadJsonOrThrowAsync<T>(HttpResponseMessage response, CancellationToken ct)
    {
        if (!response.IsSuccessStatusCode)
        {
            throw await ParseApiExceptionAsync(response, ct);
        }

        var result = await response.Content.ReadFromJsonAsync<T>(JsonOptions, ct);
        return result ?? throw new ApiException(
            (int)response.StatusCode,
            "Respuesta vacía",
            "El servidor devolvió una respuesta vacía inesperada.");
    }

    private static async Task<ApiException> ParseApiExceptionAsync(HttpResponseMessage response, CancellationToken ct)
    {
        var statusCode = (int)response.StatusCode;
        var title = response.ReasonPhrase ?? "Error en la solicitud";
        var detail = $"La solicitud falló con estado HTTP {statusCode}.";
        string? errorCode = null;
        Dictionary<string, string[]> errors = new(StringComparer.OrdinalIgnoreCase);

        var content = await response.Content.ReadAsStringAsync(ct);
        if (string.IsNullOrWhiteSpace(content))
        {
            return new ApiException(statusCode, title, detail, errorCode, errors);
        }

        try
        {
            using var document = JsonDocument.Parse(content);
            var root = document.RootElement;

            if (root.ValueKind == JsonValueKind.Object)
            {
                if (TryGetStringProperty(root, "title", out var parsedTitle))
                {
                    title = parsedTitle;
                }

                if (TryGetStringProperty(root, "detail", out var parsedDetail))
                {
                    detail = parsedDetail;
                }

                if (TryGetStringProperty(root, "code", out var parsedCode))
                {
                    errorCode = parsedCode;
                }

                if (TryGetObjectProperty(root, "errors", out var errorsElement))
                {
                    foreach (var property in errorsElement.EnumerateObject())
                    {
                        if (property.Value.ValueKind == JsonValueKind.Array)
                        {
                            var messages = property.Value.EnumerateArray()
                                .Where(item => item.ValueKind == JsonValueKind.String)
                                .Select(item => item.GetString() ?? string.Empty)
                                .Where(msg => !string.IsNullOrWhiteSpace(msg))
                                .ToArray();

                            if (messages.Length > 0)
                            {
                                errors[property.Name] = messages;
                            }
                        }
                    }
                }
            }
        }
        catch (JsonException)
        {
            detail = content;
        }

        return new ApiException(statusCode, title, detail, errorCode, errors);
    }

    private static bool TryGetStringProperty(JsonElement root, string name, out string value)
    {
        foreach (var prop in root.EnumerateObject())
        {
            if (string.Equals(prop.Name, name, StringComparison.OrdinalIgnoreCase)
                && prop.Value.ValueKind == JsonValueKind.String)
            {
                value = prop.Value.GetString() ?? string.Empty;
                return !string.IsNullOrWhiteSpace(value);
            }
        }

        value = string.Empty;
        return false;
    }

    private static bool TryGetObjectProperty(JsonElement root, string name, out JsonElement value)
    {
        foreach (var prop in root.EnumerateObject())
        {
            if (string.Equals(prop.Name, name, StringComparison.OrdinalIgnoreCase)
                && prop.Value.ValueKind == JsonValueKind.Object)
            {
                value = prop.Value;
                return true;
            }
        }

        value = default;
        return false;
    }

    private sealed record CreatedIdResponse(Guid Id);
}
