using Application.Interfaces.Ticketing;
using Domain.Ticketing.Entities;
using Domain.Ticketing.Enums;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public sealed class SeatHoldRepository(ConcertTicketingDbContext context) : ISeatHoldRepository
{
    public async Task<SeatHold?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await context.SeatHolds
            .FirstOrDefaultAsync(h => h.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<SeatHold>> GetExpiredActiveAsync(
        DateTime currentUtc, CancellationToken cancellationToken = default)
    {
        return await context.SeatHolds
            .Where(h => h.Status == SeatHoldStatus.Active && h.ExpiresAtUtc <= currentUtc)
            .OrderBy(h => h.ExpiresAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(SeatHold hold, CancellationToken cancellationToken = default)
    {
        await context.SeatHolds.AddAsync(hold, cancellationToken);
    }

    public void Update(SeatHold hold) => context.UpdateIfDetached(hold);
}