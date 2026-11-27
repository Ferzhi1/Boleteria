using Application.Ticketing.Commands.HoldSeats;
using Application.Ticketing.Commands.ReleaseExpiredHolds;
using Application.Ticketing.DTOs;
using Application.Ticketing.Queries.GetConcertSeats;
using Application.Ticketing.Queries.GetCustomerTickets;
using MediatR;

namespace Api.Endpoints;

public static class TicketingEndpoints
{
    public static IEndpointRouteBuilder MapTicketingEndpoints(this IEndpointRouteBuilder app)
    {
        var concertSeatsGroup = app.MapGroup("/api/concerts/{concertId:guid}/seats")
            .WithTags("Ticketing");

        concertSeatsGroup.MapGet("/", GetConcertSeatsAsync)
            .WithName("GetConcertSeats")
            .Produces<IReadOnlyList<SeatDto>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        var holdsGroup = app.MapGroup("/api/holds")
            .WithTags("Ticketing");

        holdsGroup.MapPost("/", HoldSeatsAsync)
            .WithName("HoldSeats")
            .Produces<SeatHoldDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        holdsGroup.MapPost("/release-expired", ReleaseExpiredHoldsAsync)
            .WithName("ReleaseExpiredHolds")
            .Produces(StatusCodes.Status200OK);

        var customerTicketsGroup = app.MapGroup("/api/customers/{customerId:guid}/tickets")
            .WithTags("Ticketing");

        customerTicketsGroup.MapGet("/", GetCustomerTicketsAsync)
            .WithName("GetCustomerTickets")
            .Produces<IReadOnlyList<TicketDto>>(StatusCodes.Status200OK)
            .ProducesValidationProblem();

        return app;
    }

    private static async Task<IResult> GetConcertSeatsAsync(
        Guid concertId,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var seats = await sender.Send(new GetConcertSeatsQuery(concertId), cancellationToken);
        return Results.Ok(seats);
    }

    private static async Task<IResult> HoldSeatsAsync(
        HoldSeatsCommand command,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(command, cancellationToken);
        return Results.Created($"/api/holds/{result.Id}", result);
    }

    private static async Task<IResult> ReleaseExpiredHoldsAsync(
        ISender sender,
        CancellationToken cancellationToken)
    {
        var releasedCount = await sender.Send(new ReleaseExpiredHoldsCommand(), cancellationToken);
        return Results.Ok(new { releasedCount });
    }

    private static async Task<IResult> GetCustomerTicketsAsync(
        Guid customerId,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var tickets = await sender.Send(new GetCustomerTicketsQuery(customerId), cancellationToken);
        return Results.Ok(tickets);
    }
}
