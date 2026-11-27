using Application.Interfaces.Catalog;
using Domain.Catalog.Entities;
using Domain.Catalog.Enums;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public sealed class ConcertRepository(ConcertTicketingDbContext context) : IConcertRepository
{
    public async Task<Concert?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await context.Concerts
            .Include(c => c.TicketTiers)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<Concert>> GetUpcomingAsync(
        DateTime fromUtc, CancellationToken cancellationToken = default)
    {
        return await context.Concerts
            .Include(c => c.TicketTiers)
            .Where(c => c.EventDateUtc >= fromUtc
                && (c.Status == ConcertStatus.Published
                    || c.Status == ConcertStatus.OnSale
                    || c.Status == ConcertStatus.SoldOut))
            .OrderBy(c => c.EventDateUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Concert concert, CancellationToken cancellationToken = default)
    {
        await context.Concerts.AddAsync(concert, cancellationToken);
    }

    public void Update(Concert concert) => context.UpdateIfDetached(concert);
}