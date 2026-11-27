using Application.Interfaces;
using Domain.Catalog.Entities;
using Domain.Identity.Entities;
using Domain.Ordering.Entities;
using Domain.Ticketing.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence;

/// <summary>
/// DbContext de ConcertTicketing. Un DbSet por Aggregate Root; las entidades hijas
/// (TicketTier, VenueSection, OrderItem) se alcanzan a través de su agregado.
/// El despacho de Domain Events vive en <see cref="UnitOfWork"/> (IUnitOfWork).
/// </summary>
public sealed class ConcertTicketingDbContext(DbContextOptions<ConcertTicketingDbContext> options)
    : DbContext(options)
{
    public DbSet<Concert> Concerts => Set<Concert>();
    public DbSet<Venue> Venues => Set<Venue>();
    public DbSet<ConcertSeat> ConcertSeats => Set<ConcertSeat>();
    public DbSet<SeatHold> SeatHolds => Set<SeatHold>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<Customer> Customers => Set<Customer>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ConcertTicketingDbContext).Assembly);
    }
}