using Application.Interfaces.Catalog;
using Domain.Catalog.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public sealed class VenueRepository(ConcertTicketingDbContext context) : IVenueRepository
{
    public async Task<Venue?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await context.Venues
            .Include(v => v.Sections)
            .FirstOrDefaultAsync(v => v.Id == id, cancellationToken);
    }

    public async Task AddAsync(Venue venue, CancellationToken cancellationToken = default)
    {
        await context.Venues.AddAsync(venue, cancellationToken);
    }
}