using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure.Persistence;

/// <summary>
/// Inicialización de la base de datos para desarrollo.
/// PENDIENTE: generar migraciones EF Core y reemplazar EnsureCreated por Database.Migrate().
/// El host (Api) debe llamar a <c>await app.Services.InitializeDatabaseAsync()</c> al arrancar.
/// </summary>
public static class DatabaseInitializer
{
    public static async Task InitializeDatabaseAsync(
        this IServiceProvider services,
        CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ConcertTicketingDbContext>();
        await context.Database.EnsureCreatedAsync(cancellationToken);
    }
}