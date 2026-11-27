using Bunit;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using UI.Client.Contracts;
using UI.Client.Pages;
using UI.Client.Services;
using UI.Client.Validation;

namespace UI.UnitTests.Pages;

public sealed class CheckoutTests : BunitContext
{
    [Fact]
    public void CreateOrderAndPay_WhenHoldIsActive_CreatesOrderProcessesPaymentAndShowsConfirmation()
    {
        // Arrange
        var concertId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var holdId = Guid.NewGuid();
        var seatId = Guid.NewGuid();
        var orderId = Guid.NewGuid();

        var state = new BookingStateContainer();
        state.SetActiveHold(new SeatHoldDto(holdId, concertId, customerId, [seatId], DateTime.UtcNow.AddMinutes(8), "Active"));

        var pendingOrder = new OrderDto(
            orderId,
            customerId,
            holdId,
            "PendingPayment",
            180m,
            "USD",
            DateTime.UtcNow,
            [new OrderItemDto(Guid.NewGuid(), concertId, seatId, "VIP - Fila A - Asiento 1", 180m, "USD")]);

        var paidOrder = pendingOrder with { Status = "Paid" };

        var apiClient = Substitute.For<IConcertTicketingApiClient>();
        apiClient.CreateOrderFromHoldAsync(holdId, Arg.Any<CancellationToken>()).Returns(pendingOrder);
        apiClient.PayOrderAsync(orderId, "tok_visa_dev", Arg.Any<CancellationToken>()).Returns(paidOrder);

        Services.AddSingleton(apiClient);
        Services.AddSingleton(state);
        Services.AddScoped<IValidator<PaymentFormModel>, PaymentFormModelValidator>();

        var cut = Render<Checkout>();

        // Act 1: Crear orden
        cut.FindAll("button").First(b => b.TextContent.Contains("Crear orden de pago")).Click();

        // Assert 1
        apiClient.Received(1).CreateOrderFromHoldAsync(holdId, Arg.Any<CancellationToken>());
        Assert.Contains("Resumen de la orden", cut.Markup);
        Assert.Contains("180.00 USD", cut.Markup);

        // Act 2: Pagar orden
        cut.Find("form").Submit();

        // Assert 2
        apiClient.Received(1).PayOrderAsync(orderId, "tok_visa_dev", Arg.Any<CancellationToken>());
        Assert.Contains("¡Tus boletos fueron emitidos!", cut.Markup);
        Assert.Null(state.ActiveHold);
        Assert.Null(state.CurrentOrder);
    }

    [Fact]
    public void PayOrder_WhenApiThrowsValidationException_DisplaysAlertAndServerFieldErrors()
    {
        // Arrange
        var customerId = Guid.NewGuid();
        var holdId = Guid.NewGuid();
        var orderId = Guid.NewGuid();
        var concertId = Guid.NewGuid();
        var seatId = Guid.NewGuid();

        var state = new BookingStateContainer();
        state.SetCurrentOrder(new OrderDto(
            orderId,
            customerId,
            holdId,
            "PendingPayment",
            100m,
            "USD",
            DateTime.UtcNow,
            [new OrderItemDto(Guid.NewGuid(), concertId, seatId, "VIP - Fila A - Asiento 1", 100m, "USD")]));

        var apiClient = Substitute.For<IConcertTicketingApiClient>();
        apiClient.PayOrderAsync(orderId, Arg.Any<string>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new ApiException(
                400,
                "Error de validación",
                "Pago rechazado por validación.",
                errors: new Dictionary<string, string[]>
                {
                    ["PaymentMethodToken"] = ["El token de pago fue rechazado."]
                }));

        Services.AddSingleton(apiClient);
        Services.AddSingleton(state);
        Services.AddScoped<IValidator<PaymentFormModel>, PaymentFormModelValidator>();

        var cut = Render<Checkout>();

        // Act
        cut.Find("form").Submit();

        // Assert
        var alert = cut.Find("[role='alert']");
        Assert.Contains("Pago rechazado por validación.", alert.TextContent);
        Assert.Contains("El token de pago fue rechazado.", cut.Markup);
    }
}
