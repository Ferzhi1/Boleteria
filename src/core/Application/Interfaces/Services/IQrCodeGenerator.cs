namespace Application.Interfaces.Services;

public interface IQrCodeGenerator
{
    /// <summary>Genera el payload firmado que se codificará como QR del boleto.</summary>
    string GeneratePayload(Guid ticketId, string serialNumber, Guid concertId);
}
