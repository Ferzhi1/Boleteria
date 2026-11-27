using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

/// <summary>
/// Utilidad compartida por los repositorios para marcar agregados como modificados
/// sin duplicar instancias trackeadas.
/// </summary>
internal static class RepositoryUpdateExtensions
{
    /// <summary>
    /// Si el agregado ya está trackeado por el contexto, los cambios ya se detectan
    /// por snapshot y no se hace nada. Solo se adjunta con Update cuando está detached.
    /// </summary>
    public static void UpdateIfDetached<TEntity>(this DbContext context, TEntity entity)
        where TEntity : class
    {
        if (context.Entry(entity).State == EntityState.Detached)
        {
            context.Update(entity);
        }
    }
}