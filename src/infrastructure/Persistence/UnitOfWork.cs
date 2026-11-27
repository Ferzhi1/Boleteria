using Application.Common.Events;
using Application.Interfaces;
using Domain.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence;

/// <summary>
/// Implementación de <see cref="IUnitOfWork"/> sobre el DbContext.
/// Flujo: captura los Domain Events pendientes ANTES de guardar (para no perderlos),
/// persiste los cambios, publica cada evento como <c>DomainEventNotification&lt;T&gt;</c>
/// vía MediatR y finalmente limpia los eventos de los agregados.
/// Domain permanece libre de dependencias externas: el wrapper genérico se construye
/// con reflexión a partir del tipo concreto del evento.
/// </summary>
public sealed class UnitOfWork(ConcertTicketingDbContext context, IPublisher publisher) : IUnitOfWork
{
    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var aggregatesWithEvents = context.ChangeTracker
            .Entries<AggregateRoot<Guid>>()
            .Where(entry => entry.Entity.DomainEvents.Count > 0)
            .Select(entry => entry.Entity)
            .ToList();

        var domainEvents = aggregatesWithEvents
            .SelectMany(aggregate => aggregate.DomainEvents)
            .ToList();

        var result = await context.SaveChangesAsync(cancellationToken);

        foreach (var aggregate in aggregatesWithEvents)
        {
            aggregate.ClearDomainEvents();
        }

        foreach (var domainEvent in domainEvents)
        {
            var notificationType = typeof(DomainEventNotification<>).MakeGenericType(domainEvent.GetType());
            var notification = (INotification)Activator.CreateInstance(notificationType, domainEvent)!;
            await publisher.Publish(notification, cancellationToken);
        }

        return result;
    }
}