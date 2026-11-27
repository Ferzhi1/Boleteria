using Domain.Common;
using Domain.ValueObjects;

namespace Domain.Catalog.Entities;

public sealed class Venue : AggregateRoot<Guid>
{
    private readonly List<VenueSection> _sections = [];

    public string Name { get; private set; } = string.Empty;
    public VenueAddress Address { get; private set; } = default!;
    public IReadOnlyCollection<VenueSection> Sections => _sections.AsReadOnly();
    public int TotalCapacity => _sections.Sum(s => s.Capacity);

    private Venue()
    {
    }

    private Venue(Guid id, string name, VenueAddress address) : base(id)
    {
        Name = name;
        Address = address;
    }

    public static Venue Create(string name, VenueAddress address)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("El nombre del recinto es obligatorio.", "venue_name_required");
        }

        ArgumentNullException.ThrowIfNull(address);

        return new Venue(Guid.NewGuid(), name.Trim(), address);
    }

    public VenueSection AddSection(string sectionName, int rowsCount, int seatsPerRow)
    {
        if (_sections.Any(s => string.Equals(s.Name, sectionName?.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            throw new DomainException($"El recinto ya cuenta con una sección llamada '{sectionName}'.", "duplicate_venue_section");
        }

        var section = VenueSection.Create(sectionName ?? string.Empty, rowsCount, seatsPerRow);
        _sections.Add(section);
        return section;
    }
}
