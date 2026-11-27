using Application.Interfaces;
using Application.Interfaces.Catalog;
using Application.Interfaces.Identity;
using Application.Interfaces.Ticketing;
using Domain.Catalog.Entities;
using Domain.Identity.Entities;
using Domain.Ticketing.Entities;
using Domain.ValueObjects;
using Microsoft.Extensions.DependencyInjection;

namespace Api.IntegrationTests;

internal static class IntegrationTestDataSeeder
{
    public static async Task<Venue> SeedVenueAsync(
        this ConcertTicketingWebApplicationFactory factory,
        string name = "Arena Test",
        int rowsCount = 2,
        int seatsPerRow = 4)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var venueRepository = scope.ServiceProvider.GetRequiredService<IVenueRepository>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        var venue = Venue.Create(
            name,
            VenueAddress.Create("Calle Falsa 123", "Ciudad de México", "México", "06600"));
        venue.AddSection("VIP", rowsCount, seatsPerRow);

        await venueRepository.AddAsync(venue);
        await unitOfWork.SaveChangesAsync();

        return venue;
    }

    public static async Task<SeededConcertResult> SeedConcertWithSeatsAsync(
        this ConcertTicketingWebApplicationFactory factory,
        string title = "Tour Nocturno",
        string artistName = "Banda Estelar",
        string description = "Concierto en vivo de prueba",
        int daysFromNow = 30,
        bool publish = true,
        bool openSales = true,
        int rowsCount = 1,
        int seatsPerRow = 3,
        decimal priceAmount = 150m)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var venueRepository = scope.ServiceProvider.GetRequiredService<IVenueRepository>();
        var concertRepository = scope.ServiceProvider.GetRequiredService<IConcertRepository>();
        var seatRepository = scope.ServiceProvider.GetRequiredService<ISeatRepository>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var clock = scope.ServiceProvider.GetRequiredService<IDateTimeProvider>();

        var now = clock.UtcNow;
        var venue = Venue.Create(
            $"Venue-{Guid.NewGuid():N}"[..16],
            VenueAddress.Create("Av. Principal 100", "Monterrey", "México", "64000"));
        var section = venue.AddSection("VIP", rowsCount, seatsPerRow);
        await venueRepository.AddAsync(venue);

        var concert = Concert.Create(
            title,
            artistName,
            description,
            now.AddDays(daysFromNow),
            venue.Id,
            now);

        var tier = concert.AddTicketTier(section.Name, Money.Create(priceAmount, "USD"), section.Capacity);
        if (publish)
        {
            concert.Publish();
        }

        if (openSales)
        {
            concert.OpenSales();
        }

        await concertRepository.AddAsync(concert);

        var seats = new List<ConcertSeat>();
        for (var rowIndex = 0; rowIndex < section.RowsCount; rowIndex++)
        {
            var rowLabel = ((char)('A' + rowIndex)).ToString();
            for (var seatNumber = 1; seatNumber <= section.SeatsPerRow; seatNumber++)
            {
                seats.Add(ConcertSeat.Create(
                    concert.Id,
                    tier.Id,
                    SeatCoordinate.Create(section.Name, rowLabel, seatNumber),
                    Money.Create(tier.Price.Amount, tier.Price.Currency)));
            }
        }

        await seatRepository.AddRangeAsync(seats);
        await unitOfWork.SaveChangesAsync();

        return new SeededConcertResult(venue.Id, concert.Id, tier.Id, seats.Select(s => s.Id).ToList());
    }

    public static async Task<Customer> SeedCustomerAsync(
        this ConcertTicketingWebApplicationFactory factory,
        string email = "cliente@ejemplo.com")
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var customerRepository = scope.ServiceProvider.GetRequiredService<ICustomerRepository>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var clock = scope.ServiceProvider.GetRequiredService<IDateTimeProvider>();

        var customer = Customer.Register(
            "Ana",
            "Pérez",
            Email.Create(email),
            "+525512345678",
            clock.UtcNow);

        await customerRepository.AddAsync(customer);
        await unitOfWork.SaveChangesAsync();

        return customer;
    }

    public static async Task<SeatHold> SeedExpiredHoldAsync(
        this ConcertTicketingWebApplicationFactory factory,
        Guid concertId,
        Guid customerId,
        IReadOnlyCollection<Guid> seatIds)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var seatRepository = scope.ServiceProvider.GetRequiredService<ISeatRepository>();
        var seatHoldRepository = scope.ServiceProvider.GetRequiredService<ISeatHoldRepository>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var clock = scope.ServiceProvider.GetRequiredService<IDateTimeProvider>();

        var hold = SeatHold.Create(
            concertId,
            customerId,
            seatIds,
            clock.UtcNow.AddMinutes(-20),
            TimeSpan.FromMinutes(10));

        var seats = await seatRepository.GetByIdsAsync(seatIds);
        foreach (var seat in seats)
        {
            seat.Hold(hold.Id);
            seatRepository.Update(seat);
        }

        await seatHoldRepository.AddAsync(hold);
        await unitOfWork.SaveChangesAsync();

        return hold;
    }
}

internal sealed record SeededConcertResult(
    Guid VenueId,
    Guid ConcertId,
    Guid TicketTierId,
    IReadOnlyList<Guid> SeatIds);
