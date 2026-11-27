using Application.Interfaces.Ticketing;
using Domain.Ticketing.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public sealed class TicketRepository(ConcertTicketingDbContext context) : ITicketRepository
{
    public async Task<Ticket?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await context.Tickets
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<Ticket>> GetByCustomerAsync(
        Guid customerId, CancellationToken cancellationToken = default)
    {
        return await context.Tickets
            .Where(t => t.CustomerId == customerId)
            .OrderByDescending(t => t.IssuedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> ExistsBySerialNumberAsync(
        string serialNumber, CancellationToken cancellationToken = default)
    {
        return await context.Tickets
            .AnyAsync(t => t.SerialNumber == serialNumber, cancellationToken);
    }

    public async Task AddRangeAsync(IEnumerable<Ticket> tickets, CancellationToken cancellationToken = default)
    {
        await context.Tickets.AddRangeAsync(tickets, cancellationToken);
    }

    public void Update(Ticket ticket) => context.UpdateIfDetached(ticket);
}