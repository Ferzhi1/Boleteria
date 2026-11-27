using Application.Catalog.Commands.CreateConcert;
using Application.Catalog.Commands.PublishConcert;
using Application.Catalog.DTOs;
using Application.Catalog.Queries.GetConcertById;
using Application.Catalog.Queries.GetUpcomingConcerts;
using MediatR;

namespace Api.Endpoints;

public static class CatalogEndpoints
{
    public static IEndpointRouteBuilder MapCatalogEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/concerts")
            .WithTags("Catalog");

        group.MapGet("/", GetUpcomingConcertsAsync)
            .WithName("GetUpcomingConcerts")
            .Produces<IReadOnlyList<ConcertDto>>(StatusCodes.Status200OK);

        group.MapGet("/{concertId:guid}", GetConcertByIdAsync)
            .WithName("GetConcertById")
            .Produces<ConcertDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", CreateConcertAsync)
            .WithName("CreateConcert")
            .Produces(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/{concertId:guid}/publish", PublishConcertAsync)
            .WithName("PublishConcert")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }

    private static async Task<IResult> GetUpcomingConcertsAsync(
        string? artist,
        string? search,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var concerts = await sender.Send(new GetUpcomingConcertsQuery(), cancellationToken);

        if (!string.IsNullOrWhiteSpace(artist))
        {
            var artistFilter = artist.Trim();
            concerts = concerts
                .Where(c => c.ArtistName.Contains(artistFilter, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var searchTerm = search.Trim();
            concerts = concerts
                .Where(c => c.Title.Contains(searchTerm, StringComparison.OrdinalIgnoreCase)
                    || c.ArtistName.Contains(searchTerm, StringComparison.OrdinalIgnoreCase)
                    || c.Description.Contains(searchTerm, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        return Results.Ok(concerts);
    }

    private static async Task<IResult> GetConcertByIdAsync(
        Guid concertId,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var concert = await sender.Send(new GetConcertByIdQuery(concertId), cancellationToken);
        return Results.Ok(concert);
    }

    private static async Task<IResult> CreateConcertAsync(
        CreateConcertCommand command,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var id = await sender.Send(command, cancellationToken);
        return Results.Created($"/api/concerts/{id}", new { id });
    }

    private static async Task<IResult> PublishConcertAsync(
        Guid concertId,
        ISender sender,
        CancellationToken cancellationToken)
    {
        await sender.Send(new PublishConcertCommand(concertId), cancellationToken);
        return Results.NoContent();
    }
}
