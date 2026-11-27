using Application.Interfaces.Ticketing;
using Domain.Ticketing.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public sealed class SeatRepository(ConcertTicketingDbContext context) : ISeatRepository
{
    public async Task<ConcertSeat?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await context.ConcertSeats
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<ConcertSeat>> GetByIdsAsync(
        IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default)
    {
        return await context.ConcertSeats
            .Where(s => ids.Contains(s.Id))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ConcertSeat>> GetByConcertAsync(
        Guid concertId, CancellationToken cancellationToken = default)
    {
        return await context.ConcertSeats
            .Where(s => s.ConcertId == concertId)
            .OrderBy(s => s.Coordinate.SectionName)
            .ThenBy(s => s.Coordinate.Row)
            .ThenBy(s => s.Coordinate.SeatNumber)
            .ToListAsync(cancellationToken);
    }

    public async Task AddRangeAsync(IEnumerable<ConcertSeat> seats, CancellationToken cancellationToken = default)
    {
        await context.ConcertSeats.AddRangeAsync(seats, cancellationToken);
    }

    public void Update(ConcertSeat seat) => context.UpdateIfDetached(seat);
}