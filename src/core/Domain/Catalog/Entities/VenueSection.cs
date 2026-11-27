using Domain.Common;

namespace Domain.Catalog.Entities;

public sealed class VenueSection : Entity<Guid>
{
    public string Name { get; private set; } = string.Empty;
    public int RowsCount { get; private set; }
    public int SeatsPerRow { get; private set; }
    public int Capacity => RowsCount * SeatsPerRow;

    private VenueSection()
    {
    }

    private VenueSection(Guid id, string name, int rowsCount, int seatsPerRow) : base(id)
    {
        Name = name;
        RowsCount = rowsCount;
        SeatsPerRow = seatsPerRow;
    }

    public static VenueSection Create(string name, int rowsCount, int seatsPerRow)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("El nombre de la sección del recinto es obligatorio.", "section_name_required");
        }

        if (rowsCount <= 0 || seatsPerRow <= 0)
        {
            throw new DomainException("Las filas y asientos por fila deben ser mayores que cero.", "invalid_section_dimensions");
        }

        return new VenueSection(Guid.NewGuid(), name.Trim(), rowsCount, seatsPerRow);
    }
}
