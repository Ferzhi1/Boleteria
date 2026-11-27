using Domain.Common;

namespace Domain.ValueObjects;

public sealed class SeatCoordinate : ValueObject
{
    public string SectionName { get; private set; } = string.Empty;
    public string Row { get; private set; } = string.Empty;
    public int SeatNumber { get; private set; }

    private SeatCoordinate()
    {
    }

    private SeatCoordinate(string sectionName, string row, int seatNumber)
    {
        SectionName = sectionName;
        Row = row;
        SeatNumber = seatNumber;
    }

    public static SeatCoordinate Create(string sectionName, string row, int seatNumber)
    {
        if (string.IsNullOrWhiteSpace(sectionName))
        {
            throw new DomainException("La sección del asiento es obligatoria.", "seat_section_required");
        }

        if (string.IsNullOrWhiteSpace(row))
        {
            throw new DomainException("La fila del asiento es obligatoria.", "seat_row_required");
        }

        if (seatNumber <= 0)
        {
            throw new DomainException("El número de asiento debe ser mayor que cero.", "invalid_seat_number");
        }

        return new SeatCoordinate(sectionName.Trim(), row.Trim().ToUpperInvariant(), seatNumber);
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return SectionName.ToUpperInvariant();
        yield return Row;
        yield return SeatNumber;
    }

    public override string ToString() => $"{SectionName} - Fila {Row} - Asiento {SeatNumber}";
}
