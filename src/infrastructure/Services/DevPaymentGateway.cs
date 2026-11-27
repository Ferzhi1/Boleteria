using Application.Interfaces.Services;
using Domain.ValueObjects;

namespace Infrastructure.Services;

/// <summary>
/// STUB DE DESARROLLO — NO USAR EN PRODUCCIÓN.
/// Pasarela de pagos simulada: aprueba cualquier cobro y devuelve una referencia
/// con formato <c>PAY-{guid:N}</c>. Debe reemplazarse por una implementación real
/// (Stripe, MercadoPago, etc.) que implemente <see cref="IPaymentGateway"/>;
/// el resto de la aplicación no cambia gracias a la inversión de dependencias.
/// </summary>
public sealed class DevPaymentGateway : IPaymentGateway
{
    public Task<PaymentResult> ChargeAsync(
        Guid orderId,
        Money amount,
        string paymentMethodToken,
        CancellationToken cancellationToken = default)
    {
        var reference = $"PAY-{Guid.NewGuid():N}";
        return Task.FromResult(new PaymentResult(true, reference, null));
    }
}