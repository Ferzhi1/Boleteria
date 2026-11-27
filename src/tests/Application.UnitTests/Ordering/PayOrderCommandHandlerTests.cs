using Application.Common.Exceptions;
using Application.Interfaces;
using Application.Interfaces.Ordering;
using Application.Interfaces.Services;
using Application.Ordering.Commands.PayOrder;
using Domain.Common;
using Domain.Ordering.Entities;
using Domain.Ordering.Enums;
using Domain.ValueObjects;
using NSubstitute;

namespace Application.UnitTests.Ordering;

public class PayOrderCommandHandlerTests
{
    private readonly IOrderRepository _orderRepository = Substitute.For<IOrderRepository>();
    private readonly IPaymentGateway _paymentGateway = Substitute.For<IPaymentGateway>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly PayOrderCommandHandler _handler;

    public PayOrderCommandHandlerTests()
    {
        _handler = new PayOrderCommandHandler(
            _orderRepository, _paymentGateway, _unitOfWork,
            TestHelpers.CreateClock(), TestHelpers.CreateMapper());
    }

    private Order CreatePendingOrder()
    {
        var items = new List<OrderItem>
        {
            OrderItem.Create(Guid.NewGuid(), Guid.NewGuid(),
                SeatCoordinate.Create("General", "A", 1), Money.Create(60m))
        };
        return Order.Create(Guid.NewGuid(), Guid.NewGuid(), items, TestHelpers.NowUtc);
    }

    private void SetupOrder(Order? order) =>
        _orderRepository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(order);

    private void SetupPayment(PaymentResult result) =>
        _paymentGateway.ChargeAsync(
            Arg.Any<Guid>(), Arg.Any<Money>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(result);

    [Fact]
    public async Task Handle_WithSuccessfulPayment_Should_MarkOrderPaid()
    {
        var order = CreatePendingOrder();
        SetupOrder(order);
        SetupPayment(new PaymentResult(true, "PAY-999", null));

        var dto = await _handler.Handle(new PayOrderCommand(order.Id, "tok_visa"), CancellationToken.None);

        Assert.Equal("Paid", dto.Status);
        Assert.Equal(OrderStatus.Paid, order.Status);
        Assert.Equal("PAY-999", order.PaymentReference);
        _orderRepository.Received(1).Update(order);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WithDeclinedPayment_Should_ThrowDomainException_AndNotSave()
    {
        var order = CreatePendingOrder();
        SetupOrder(order);
        SetupPayment(new PaymentResult(false, null, "Fondos insuficientes"));

        var exception = await Assert.ThrowsAsync<DomainException>(() =>
            _handler.Handle(new PayOrderCommand(order.Id, "tok_visa"), CancellationToken.None));

        Assert.Equal("Fondos insuficientes", exception.Message);
        Assert.Equal(OrderStatus.PendingPayment, order.Status);
        await _unitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync(default);
    }

    [Fact]
    public async Task Handle_WithSucceededButMissingReference_Should_ThrowDomainException()
    {
        var order = CreatePendingOrder();
        SetupOrder(order);
        SetupPayment(new PaymentResult(true, " ", null));

        await Assert.ThrowsAsync<DomainException>(() =>
            _handler.Handle(new PayOrderCommand(order.Id, "tok_visa"), CancellationToken.None));
    }

    [Fact]
    public async Task Handle_WithUnknownOrder_Should_ThrowNotFound()
    {
        SetupOrder(null);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            _handler.Handle(new PayOrderCommand(Guid.NewGuid(), "tok_visa"), CancellationToken.None));

        await _paymentGateway.DidNotReceiveWithAnyArgs()
            .ChargeAsync(default, default!, default!, default);
    }

    [Fact]
    public async Task Handle_Should_ChargeExactOrderTotal()
    {
        var order = CreatePendingOrder();
        SetupOrder(order);
        SetupPayment(new PaymentResult(true, "PAY-1", null));

        await _handler.Handle(new PayOrderCommand(order.Id, "tok_visa"), CancellationToken.None);

        await _paymentGateway.Received(1).ChargeAsync(
            order.Id,
            Arg.Is<Money>(m => m.Amount == 60m && m.Currency == "USD"),
            "tok_visa",
            Arg.Any<CancellationToken>());
    }
}
