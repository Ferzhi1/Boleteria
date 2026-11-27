using Application.Interfaces;

namespace Infrastructure.Services;

/// <summary>Reloj del sistema. Registrado como singleton.</summary>
public sealed class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
}