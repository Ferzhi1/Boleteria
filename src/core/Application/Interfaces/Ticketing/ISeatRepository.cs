using Domain.Ticketing.Entities;

namespace Application.Interfaces.Ticketing;

public interface ISeatRepository
{
    Task<ConcertSeat?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ConcertSeat>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ConcertSeat>> GetByConcertAsync(Guid concertId, CancellationToken cancellationToken = default);
    Task AddRangeAsync(IEnumerable<ConcertSeat> seats, CancellationToken cancellationToken = default);
    void Update(ConcertSeat seat);
}
