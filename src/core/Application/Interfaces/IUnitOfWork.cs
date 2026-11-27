namespace Application.Interfaces;

/// <summary>
/// Confirma los cambios pendientes y despacha los Domain Events
/// acumulados en los Aggregate Roots como notificaciones de MediatR.
/// </summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
