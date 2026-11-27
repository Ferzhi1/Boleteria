namespace UI.Client.Services;

/// <summary>
/// Excepción tipada que representa una respuesta de error ProblemDetails devuelta por la API.
/// </summary>
public sealed class ApiException : Exception
{
    public int StatusCode { get; }
    public string Title { get; }
    public string Detail { get; }
    public string? ErrorCode { get; }
    public IReadOnlyDictionary<string, string[]> Errors { get; }

    public ApiException(
        int statusCode,
        string title,
        string detail,
        string? errorCode = null,
        IReadOnlyDictionary<string, string[]>? errors = null)
        : base(string.IsNullOrWhiteSpace(detail) ? title : detail)
    {
        StatusCode = statusCode;
        Title = title;
        Detail = detail;
        ErrorCode = errorCode;
        Errors = errors ?? new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
    }
}
