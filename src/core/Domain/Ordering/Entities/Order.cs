using Domain.Common;
using Domain.Ordering.Enums;
using Domain.Ordering.Events;
using Domain.ValueObjects;

namespace Domain.Ordering.Entities;

public sealed class Order : AggregateRoot<Guid>
{
    private readonly List<OrderItem> _items = [];

    public Guid CustomerId { get; private set; }
    public Guid SeatHoldId { get; private set; }
    public OrderStatus Status { get; private set; }
    public Money TotalAmount { get; private set; } = default!;
    public string? PaymentReference { get; private set; }
    public string? CancellationReason { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? PaidAtUtc { get; private set; }
    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();

    private Order()
    {
    }

    private Order(
        Guid id,
        Guid customerId,
        Guid seatHoldId,
        IReadOnlyCollection<OrderItem> items,
        Money totalAmount,
        DateTime createdAtUtc) : base(id)
    {
        CustomerId = customerId;
        SeatHoldId = seatHoldId;
        _items.AddRange(items);
        TotalAmount = totalAmount;
        Status = OrderStatus.PendingPayment;
        CreatedAtUtc = createdAtUtc;
    }

    public static Order Create(
        Guid customerId,
        Guid seatHoldId,
        IReadOnlyCollection<OrderItem> items,
        DateTime createdAtUtc)
    {
        if (customerId == Guid.Empty)
        {
            throw new DomainException("El cliente es obligatorio para crear una orden.", "customer_id_required");
        }

        if (seatHoldId == Guid.Empty)
        {
            throw new DomainException("La reserva temporal de asientos es obligatoria para crear una orden.", "seat_hold_id_required");
        }

        ArgumentNullException.ThrowIfNull(items);

        if (items.Count == 0)
        {
            throw new DomainException("La orden debe contener al menos un asiento.", "order_items_required");
        }

        var currency = items.First().UnitPrice.Currency;
        var total = items.Aggregate(Money.Zero(currency), (acc, item) => acc.Add(item.UnitPrice));

        var order = new Order(Guid.NewGuid(), customerId, seatHoldId, items, total, createdAtUtc);

        order.RaiseDomainEvent(new OrderCreatedDomainEvent(
            order.Id,
            order.CustomerId,
            order.SeatHoldId,
            order.TotalAmount));

        return order;
    }

    public void MarkAsPaid(string paymentReference, DateTime paidAtUtc)
    {
        if (Status != OrderStatus.PendingPayment)
        {
            throw new DomainException($"No se puede pagar una orden en estado '{Status}'.", "order_not_payable");
        }

        if (string.IsNullOrWhiteSpace(paymentReference))
        {
            throw new DomainException("La referencia de pago es obligatoria.", "payment_reference_required");
        }

        Status = OrderStatus.Paid;
        PaymentReference = paymentReference.Trim();
        PaidAtUtc = paidAtUtc;

        RaiseDomainEvent(new OrderPaidDomainEvent(
            Id,
            CustomerId,
            SeatHoldId,
            PaymentReference,
            paidAtUtc));
    }

    public void Cancel(string reason)
    {
        if (Status == OrderStatus.Paid)
        {
            throw new DomainException("Una orden pagada requiere un proceso de reembolso, no cancelación directa.", "cannot_cancel_paid_order");
        }

        if (Status == OrderStatus.Cancelled)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("El motivo de cancelación de la orden es obligatorio.", "order_cancellation_reason_required");
        }

        Status = OrderStatus.Cancelled;
        CancellationReason = reason.Trim();

        RaiseDomainEvent(new OrderCancelledDomainEvent(Id, CustomerId, SeatHoldId, CancellationReason));
    }
}
