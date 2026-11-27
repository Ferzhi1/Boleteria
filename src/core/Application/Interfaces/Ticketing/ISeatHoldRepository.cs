using Domain.Ticketing.Entities;

namespace Application.Interfaces.Ticketing;

public interface ISeatHoldRepository
{
    Task<SeatHold?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SeatHold>> GetExpiredActiveAsync(DateTime currentUtc, CancellationToken cancellationToken = default);
    Task AddAsync(SeatHold hold, CancellationToken cancellationToken = default);
    void Update(SeatHold hold);
}
