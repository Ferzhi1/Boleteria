using Domain.Common;
using MediatR;

namespace Application.Common.Events;

/// <summary>
/// Envuelve un evento de dominio puro como notificación de MediatR,
/// manteniendo la capa Domain libre de dependencias externas.
/// Infrastructure publica este wrapper al despachar los eventos del Aggregate Root.
/// </summary>
public sealed class DomainEventNotification<TDomainEvent> : INotification
    where TDomainEvent : IDomainEvent
{
    public TDomainEvent DomainEvent { get; }

    public DomainEventNotification(TDomainEvent domainEvent)
    {
        DomainEvent = domainEvent;
    }
}
