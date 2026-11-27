using Application.Interfaces;
using Application.Interfaces.Catalog;
using Application.Interfaces.Identity;
using Application.Interfaces.Ordering;
using Application.Interfaces.Services;
using Application.Interfaces.Ticketing;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Repositories;
using Infrastructure.Services;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Registra la capa Infrastructure. La cadena de conexión se recibe por parámetro
    /// para poder cambiar de proveedor (hoy Sqlite como proveedor de desarrollo).
    /// </summary>
    /// <param name="services">Contenedor de servicios.</param>
    /// <param name="connectionString">Cadena de conexión Sqlite (ej. "Data Source=concertticketing.db").</param>
    /// <param name="qrSigningKey">
    /// Clave HMAC para firmar los payloads QR. En producción debe venir de configuración
    /// segura (user-secrets / KeyVault). Si se omite, se usa una clave de desarrollo.
    /// </param>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        string connectionString,
        string? qrSigningKey = null)
    {
        services.AddDbContext<ConcertTicketingDbContext>(options => options.UseSqlite(connectionString));

        services.AddScoped<IUnitOfWork>(sp =>
            new UnitOfWork(
                sp.GetRequiredService<ConcertTicketingDbContext>(),
                sp.GetRequiredService<IPublisher>()));

        services.AddScoped<IConcertRepository, ConcertRepository>();
        services.AddScoped<IVenueRepository, VenueRepository>();
        services.AddScoped<ISeatRepository, SeatRepository>();
        services.AddScoped<ISeatHoldRepository, SeatHoldRepository>();
        services.AddScoped<ITicketRepository, TicketRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<ICustomerRepository, CustomerRepository>();

        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();

        // STUB de desarrollo: reemplazar por la pasarela real en producción.
        services.AddScoped<IPaymentGateway, DevPaymentGateway>();

        services.AddSingleton<IQrCodeGenerator>(
            new QrCodeGenerator(qrSigningKey ?? "concert-ticketing-dev-qr-signing-key"));

        return services;
    }
}