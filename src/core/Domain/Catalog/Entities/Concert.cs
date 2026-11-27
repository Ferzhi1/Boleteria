using Domain.Catalog.Enums;
using Domain.Catalog.Events;
using Domain.Common;
using Domain.ValueObjects;

namespace Domain.Catalog.Entities;

public sealed class Concert : AggregateRoot<Guid>
{
    private readonly List<TicketTier> _ticketTiers = [];

    public string Title { get; private set; } = string.Empty;
    public string ArtistName { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public DateTime EventDateUtc { get; private set; }
    public Guid VenueId { get; private set; }
    public ConcertStatus Status { get; private set; }
    public string? CancellationReason { get; private set; }
    public IReadOnlyCollection<TicketTier> TicketTiers => _ticketTiers.AsReadOnly();

    private Concert()
    {
    }

    private Concert(
        Guid id,
        string title,
        string artistName,
        string description,
        DateTime eventDateUtc,
        Guid venueId) : base(id)
    {
        Title = title;
        ArtistName = artistName;
        Description = description;
        EventDateUtc = eventDateUtc;
        VenueId = venueId;
        Status = ConcertStatus.Draft;
    }

    public static Concert Create(
        string title,
        string artistName,
        string description,
        DateTime eventDateUtc,
        Guid venueId,
        DateTime currentUtc)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new DomainException("El título del concierto es obligatorio.", "concert_title_required");
        }

        if (string.IsNullOrWhiteSpace(artistName))
        {
            throw new DomainException("El nombre del artista es obligatorio.", "artist_name_required");
        }

        if (venueId == Guid.Empty)
        {
            throw new DomainException("El recinto del concierto es obligatorio.", "venue_id_required");
        }

        if (eventDateUtc <= currentUtc)
        {
            throw new DomainException("La fecha del concierto debe ser en el futuro.", "invalid_concert_date");
        }

        var concert = new Concert(
            Guid.NewGuid(),
            title.Trim(),
            artistName.Trim(),
            description?.Trim() ?? string.Empty,
            eventDateUtc,
            venueId);

        concert.RaiseDomainEvent(new ConcertCreatedDomainEvent(
            concert.Id,
            concert.Title,
            concert.ArtistName,
            concert.EventDateUtc));

        return concert;
    }

    public TicketTier AddTicketTier(string name, Money price, int allocatedCapacity)
    {
        if (Status is ConcertStatus.Cancelled or ConcertStatus.Completed)
        {
            throw new DomainException("No se pueden agregar categorías a un concierto cancelado o finalizado.", "concert_not_editable");
        }

        if (_ticketTiers.Any(t => string.Equals(t.Name, name?.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            throw new DomainException($"Ya existe la categoría '{name}' en este concierto.", "duplicate_ticket_tier");
        }

        var tier = TicketTier.Create(name ?? string.Empty, price, allocatedCapacity);
        _ticketTiers.Add(tier);
        return tier;
    }

    public void Publish()
    {
        if (Status != ConcertStatus.Draft)
        {
            throw new DomainException("Solo se puede publicar un concierto en estado borrador (Draft).", "invalid_concert_transition");
        }

        if (_ticketTiers.Count == 0)
        {
            throw new DomainException("El concierto debe tener al menos una categoría de boleto antes de publicarse.", "concert_tiers_required");
        }

        Status = ConcertStatus.Published;
        RaiseDomainEvent(new ConcertPublishedDomainEvent(Id, Title, EventDateUtc));
    }

    public void OpenSales()
    {
        if (Status != ConcertStatus.Published)
        {
            throw new DomainException("El concierto debe estar publicado antes de abrir la venta de boletos.", "concert_must_be_published");
        }

        Status = ConcertStatus.OnSale;
    }

    public void MarkAsSoldOut()
    {
        if (Status != ConcertStatus.OnSale)
        {
            throw new DomainException("Solo un concierto en venta puede marcarse como agotado.", "concert_not_on_sale");
        }

        Status = ConcertStatus.SoldOut;
    }

    public void Cancel(string reason)
    {
        if (Status is ConcertStatus.Cancelled or ConcertStatus.Completed)
        {
            throw new DomainException("El concierto ya fue cancelado o completado.", "concert_already_closed");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("Debe proporcionar un motivo de cancelación.", "cancellation_reason_required");
        }

        Status = ConcertStatus.Cancelled;
        CancellationReason = reason.Trim();
        RaiseDomainEvent(new ConcertCancelledDomainEvent(Id, CancellationReason));
    }
}
