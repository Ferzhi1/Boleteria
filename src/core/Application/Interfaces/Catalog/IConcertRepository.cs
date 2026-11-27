using Domain.Catalog.Entities;

namespace Application.Interfaces.Catalog;

public interface IConcertRepository
{
    Task<Concert?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Concert>> GetUpcomingAsync(DateTime fromUtc, CancellationToken cancellationToken = default);
    Task AddAsync(Concert concert, CancellationToken cancellationToken = default);
    void Update(Concert concert);
}
