using Domain.Common;
using Domain.Ordering.Entities;
using Domain.Ordering.Enums;
using Domain.Ordering.Events;
using Domain.ValueObjects;

namespace Domain.UnitTests.Ordering;

public class OrderTests
{
    private static readonly DateTime NowUtc = new(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);

    private static List<OrderItem> CreateItems(int count, string currency = "USD") =>
        Enumerable.Range(0, count)
            .Select(i => OrderItem.Create(
                Guid.NewGuid(),
                Guid.NewGuid(),
                SeatCoordinate.Create("General", "A", i + 1),
                Money.Create(50m, currency)))
            .ToList();

    private static Order CreateOrder(int itemCount = 2) => Order.Create(
        Guid.NewGuid(),
        Guid.NewGuid(),
        CreateItems(itemCount),
        NowUtc);

    [Fact]
    public void Create_Should_ComputeTotal_And_RaiseCreatedEvent()
    {
        var order = CreateOrder(3);

        Assert.Equal(OrderStatus.PendingPayment, order.Status);
        Assert.Equal(Money.Create(150m), order.TotalAmount);
        Assert.Equal(3, order.Items.Count);
        Assert.Contains(order.DomainEvents, e => e is OrderCreatedDomainEvent);
    }

    [Fact]
    public void Create_WithNoItems_Should_Throw()
    {
        Assert.Throws<DomainException>(() => Order.Create(
            Guid.NewGuid(), Guid.NewGuid(), [], NowUtc));
    }

    [Fact]
    public void Create_WithEmptyCustomerId_Should_Throw()
    {
        Assert.Throws<DomainException>(() => Order.Create(
            Guid.Empty, Guid.NewGuid(), CreateItems(1), NowUtc));
    }

    [Fact]
    public void Create_WithEmptySeatHoldId_Should_Throw()
    {
        Assert.Throws<DomainException>(() => Order.Create(
            Guid.NewGuid(), Guid.Empty, CreateItems(1), NowUtc));
    }

    [Fact]
    public void Create_WithMixedCurrencies_Should_Throw()
    {
        var items = CreateItems(1);
        items.AddRange(CreateItems(1, "EUR"));

        Assert.Throws<DomainException>(() => Order.Create(
            Guid.NewGuid(), Guid.NewGuid(), items, NowUtc));
    }

    [Fact]
    public void MarkAsPaid_Should_SetPaid_And_RaisePaidEvent()
    {
        var order = CreateOrder();
        var paidAt = NowUtc.AddMinutes(3);

        order.MarkAsPaid("PAY-123456", paidAt);

        Assert.Equal(OrderStatus.Paid, order.Status);
        Assert.Equal("PAY-123456", order.PaymentReference);
        Assert.Equal(paidAt, order.PaidAtUtc);
        Assert.Contains(order.DomainEvents, e => e is OrderPaidDomainEvent);
    }

    [Fact]
    public void MarkAsPaid_WithEmptyReference_Should_Throw()
    {
        var order = CreateOrder();

        Assert.Throws<DomainException>(() => order.MarkAsPaid(" ", NowUtc));
    }

    [Fact]
    public void MarkAsPaid_Twice_Should_Throw()
    {
        var order = CreateOrder();
        order.MarkAsPaid("PAY-1", NowUtc);

        Assert.Throws<DomainException>(() => order.MarkAsPaid("PAY-2", NowUtc));
    }

    [Fact]
    public void Cancel_PendingOrder_Should_SetCancelled_And_RaiseEvent()
    {
        var order = CreateOrder();

        order.Cancel("Reserva expirada");

        Assert.Equal(OrderStatus.Cancelled, order.Status);
        Assert.Equal("Reserva expirada", order.CancellationReason);
        Assert.Contains(order.DomainEvents, e => e is OrderCancelledDomainEvent);
    }

    [Fact]
    public void Cancel_PaidOrder_Should_Throw()
    {
        var order = CreateOrder();
        order.MarkAsPaid("PAY-1", NowUtc);

        Assert.Throws<DomainException>(() => order.Cancel("Motivo"));
    }

    [Fact]
    public void Cancel_Twice_Should_BeIdempotent()
    {
        var order = CreateOrder();
        order.Cancel("Motivo");

        order.Cancel("Motivo");

        Assert.Equal(OrderStatus.Cancelled, order.Status);
        Assert.Single(order.DomainEvents.OfType<OrderCancelledDomainEvent>());
    }

    [Fact]
    public void Cancel_WithoutReason_Should_Throw()
    {
        var order = CreateOrder();

        Assert.Throws<DomainException>(() => order.Cancel(""));
    }
}
