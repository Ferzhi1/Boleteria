using Application.Interfaces;
using Application.Interfaces.Catalog;
using Application.Interfaces.Ticketing;
using Domain.Catalog.Entities;
using Domain.Ticketing.Entities;
using Domain.ValueObjects;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Api.Data;

/// <summary>
/// Sembrador idempotente de datos iniciales para entorno de desarrollo.
/// </summary>
public static class DevelopmentDataSeeder
{
    public static async Task SeedDevelopmentDataAsync(
        this IServiceProvider services,
        CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;
        var configuration = provider.GetRequiredService<IConfiguration>();

        if (!configuration.GetValue("SeedData:Enabled", true))
        {
            return;
        }

        var dbContext = provider.GetRequiredService<ConcertTicketingDbContext>();
        if (await dbContext.Concerts.AnyAsync(cancellationToken))
        {
            return;
        }

        var venueRepository = provider.GetRequiredService<IVenueRepository>();
        var concertRepository = provider.GetRequiredService<IConcertRepository>();
        var seatRepository = provider.GetRequiredService<ISeatRepository>();
        var unitOfWork = provider.GetRequiredService<IUnitOfWork>();
        var dateTimeProvider = provider.GetRequiredService<IDateTimeProvider>();

        var venue = Venue.Create(
            "Arena Ciudad Central",
            VenueAddress.Create("Av. Reforma 450", "Ciudad de México", "México", "06600"));

        var vipSection = venue.AddSection("VIP", rowsCount: 2, seatsPerRow: 6);
        var plateaSection = venue.AddSection("Platea", rowsCount: 3, seatsPerRow: 8);
        var generalSection = venue.AddSection("General", rowsCount: 3, seatsPerRow: 10);

        await venueRepository.AddAsync(venue, cancellationToken);

        var now = dateTimeProvider.UtcNow;
        var sectionDefinitions = new[]
        {
            (Section: vipSection, VipPrice: 180m, AltPrice: 210m),
            (Section: plateaSection, VipPrice: 110m, AltPrice: 130m),
            (Section: generalSection, VipPrice: 60m, AltPrice: 75m)
        };

        var concertConfigs = new[]
        {
            (
                Title: "Neon Horizon World Tour",
                Artist: "Aurora Pulse",
                Description: "Experiencia audiovisual inmersiva con producción 360° y repertorio completo.",
                EventDateUtc: now.AddDays(30).Date.AddHours(20),
                UseAltPricing: false
            ),
            (
                Title: "Sinfonía Eléctrica Live",
                Artist: "Los Ecos del Sur",
                Description: "Noche especial acústica y sinfónica junto a orquesta invitada.",
                EventDateUtc: now.AddDays(45).Date.AddHours(21),
                UseAltPricing: true
            )
        };

        var seats = new List<ConcertSeat>();

        foreach (var config in concertConfigs)
        {
            var concert = Concert.Create(
                config.Title,
                config.Artist,
                config.Description,
                config.EventDateUtc,
                venue.Id,
                now);

            foreach (var def in sectionDefinitions)
            {
                var amount = config.UseAltPricing ? def.AltPrice : def.VipPrice;
                var tier = concert.AddTicketTier(
                    def.Section.Name,
                    Money.Create(amount, "USD"),
                    def.Section.Capacity);

                seats.AddRange(BuildSeatsForSection(concert.Id, tier, def.Section));
            }

            concert.Publish();
            concert.OpenSales();
            await concertRepository.AddAsync(concert, cancellationToken);
        }

        await seatRepository.AddRangeAsync(seats, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static IEnumerable<ConcertSeat> BuildSeatsForSection(
        Guid concertId,
        TicketTier tier,
        VenueSection section)
    {
        for (var rowIndex = 0; rowIndex < section.RowsCount; rowIndex++)
        {
            var rowLabel = ((char)('A' + rowIndex)).ToString();
            for (var seatNumber = 1; seatNumber <= section.SeatsPerRow; seatNumber++)
            {
                yield return ConcertSeat.Create(
                    concertId,
                    tier.Id,
                    SeatCoordinate.Create(section.Name, rowLabel, seatNumber),
                    Money.Create(tier.Price.Amount, tier.Price.Currency));
            }
        }
    }
}
