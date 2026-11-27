using System.Security.Cryptography;
using System.Text;
using Application.Interfaces.Services;

namespace Infrastructure.Services;

/// <summary>
/// Genera el payload firmado que se codificará como QR del boleto.
/// Formato: <c>{ticketId:N}|{serialNumber}|{concertId:N}|{firmaBase64}</c>,
/// donde la firma es HMACSHA256 sobre los datos con una clave configurable.
/// Determinista para los mismos datos y clave; sin paquetes externos.
/// </summary>
public sealed class QrCodeGenerator : IQrCodeGenerator
{
    private readonly byte[] _signingKey;

    public QrCodeGenerator(string signingKey)
    {
        if (string.IsNullOrWhiteSpace(signingKey))
        {
            throw new ArgumentException("La clave de firma del QR es obligatoria.", nameof(signingKey));
        }

        _signingKey = Encoding.UTF8.GetBytes(signingKey);
    }

    public string GeneratePayload(Guid ticketId, string serialNumber, Guid concertId)
    {
        var data = $"{ticketId:N}|{serialNumber}|{concertId:N}";
        var signature = HMACSHA256.HashData(_signingKey, Encoding.UTF8.GetBytes(data));
        return $"{data}|{Convert.ToBase64String(signature)}";
    }
}