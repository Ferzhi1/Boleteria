using Domain.ValueObjects;

namespace Application.Interfaces.Services;

public sealed record PaymentResult(bool Succeeded, string? PaymentReference, string? ErrorMessage);

public interface IPaymentGateway
{
    Task<PaymentResult> ChargeAsync(
        Guid orderId,
        Money amount,
        string paymentMethodToken,
        CancellationToken cancellationToken = default);
}
