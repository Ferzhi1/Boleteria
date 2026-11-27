using Application.Identity.Commands.RegisterCustomer;
using Application.Identity.DTOs;
using Application.Identity.Queries.GetCustomerProfile;
using MediatR;

namespace Api.Endpoints;

public static class IdentityEndpoints
{
    public static IEndpointRouteBuilder MapIdentityEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/customers")
            .WithTags("Identity");

        group.MapPost("/", RegisterCustomerAsync)
            .WithName("RegisterCustomer")
            .Produces(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("/{customerId:guid}", GetCustomerProfileAsync)
            .WithName("GetCustomerProfile")
            .Produces<CustomerDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    private static async Task<IResult> RegisterCustomerAsync(
        RegisterCustomerCommand command,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var id = await sender.Send(command, cancellationToken);
        return Results.Created($"/api/customers/{id}", new { id });
    }

    private static async Task<IResult> GetCustomerProfileAsync(
        Guid customerId,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var customer = await sender.Send(new GetCustomerProfileQuery(customerId), cancellationToken);
        return Results.Ok(customer);
    }
}
