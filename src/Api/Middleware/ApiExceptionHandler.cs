using Application.Common.Exceptions;
using Domain.Common;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;

namespace Api.Middleware;

/// <summary>
/// Manejador global de excepciones que traduce errores de validación, dominio,
/// recursos no encontrados y concurrencia optimista en respuestas ProblemDetails RFC 9457.
/// </summary>
public sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        switch (exception)
        {
            case ApplicationValidationException validationEx:
                logger.LogWarning("Error de validación en {Path}: {Message}", httpContext.Request.Path, validationEx.Message);
                await Results.ValidationProblem(
                    errors: validationEx.Errors.ToDictionary(kvp => kvp.Key, kvp => kvp.Value),
                    title: "Error de validación",
                    detail: validationEx.Message,
                    statusCode: StatusCodes.Status400BadRequest)
                    .ExecuteAsync(httpContext);
                return true;

            case NotFoundException notFoundEx:
                logger.LogInformation("Recurso no encontrado en {Path}: {Message}", httpContext.Request.Path, notFoundEx.Message);
                await Results.Problem(
                    title: "Recurso no encontrado",
                    detail: notFoundEx.Message,
                    statusCode: StatusCodes.Status404NotFound)
                    .ExecuteAsync(httpContext);
                return true;

            case DomainException domainEx:
                logger.LogWarning("Conflicto de dominio ({Code}) en {Path}: {Message}", domainEx.Code, httpContext.Request.Path, domainEx.Message);
                await Results.Problem(
                    title: "Conflicto de regla de negocio",
                    detail: domainEx.Message,
                    statusCode: StatusCodes.Status409Conflict,
                    extensions: new Dictionary<string, object?> { ["code"] = domainEx.Code })
                    .ExecuteAsync(httpContext);
                return true;

            case DbUpdateConcurrencyException concurrencyEx:
                logger.LogWarning(concurrencyEx, "Conflicto de concurrencia optimista en {Path}", httpContext.Request.Path);
                await Results.Problem(
                    title: "Conflicto de concurrencia",
                    detail: "El recurso fue modificado por otra operación concurrente. Por favor, recargue e intente nuevamente.",
                    statusCode: StatusCodes.Status409Conflict,
                    extensions: new Dictionary<string, object?> { ["code"] = "concurrency_conflict" })
                    .ExecuteAsync(httpContext);
                return true;

            default:
                logger.LogError(exception, "Excepción no controlada en {Path}", httpContext.Request.Path);
                return false;
        }
    }
}
