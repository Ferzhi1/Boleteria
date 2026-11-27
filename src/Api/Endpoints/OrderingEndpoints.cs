using Application.Ordering.Commands.CreateOrderFromHold;
using Application.Ordering.Commands.PayOrder;
using Application.Ordering.DTOs;
using Application.Ordering.Queries.GetOrderDetails;
using MediatR;

namespace Api.Endpoints;

public static class OrderingEndpoints
{
    public static IEndpointRouteBuilder MapOrderingEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/orders")
            .WithTags("Ordering");

        group.MapPost("/", CreateOrderFromHoldAsync)
            .WithName("CreateOrderFromHold")
            .Produces<OrderDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/{orderId:guid}/pay", PayOrderAsync)
            .WithName("PayOrder")
            .Produces<OrderDto>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("/{orderId:guid}", GetOrderDetailsAsync)
            .WithName("GetOrderDetails")
            .Produces<OrderDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    private static async Task<IResult> CreateOrderFromHoldAsync(
        CreateOrderFromHoldCommand command,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var order = await sender.Send(command, cancellationToken);
        return Results.Created($"/api/orders/{order.Id}", order);
    }

    private static async Task<IResult> PayOrderAsync(
        Guid orderId,
        PayOrderRequest request,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var order = await sender.Send(
            new PayOrderCommand(orderId, request.PaymentMethodToken),
            cancellationToken);

        return Results.Ok(order);
    }

    private static async Task<IResult> GetOrderDetailsAsync(
        Guid orderId,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var order = await sender.Send(new GetOrderDetailsQuery(orderId), cancellationToken);
        return Results.Ok(order);
    }
}

public sealed record PayOrderRequest(string PaymentMethodToken);
