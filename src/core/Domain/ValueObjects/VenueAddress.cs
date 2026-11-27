using Domain.Common;

namespace Domain.ValueObjects;

public sealed class VenueAddress : ValueObject
{
    public string Street { get; private set; } = string.Empty;
    public string City { get; private set; } = string.Empty;
    public string Country { get; private set; } = string.Empty;
    public string PostalCode { get; private set; } = string.Empty;

    private VenueAddress()
    {
    }

    private VenueAddress(string street, string city, string country, string postalCode)
    {
        Street = street;
        City = city;
        Country = country;
        PostalCode = postalCode;
    }

    public static VenueAddress Create(string street, string city, string country, string postalCode)
    {
        if (string.IsNullOrWhiteSpace(street))
        {
            throw new DomainException("La calle del recinto es obligatoria.", "venue_street_required");
        }

        if (string.IsNullOrWhiteSpace(city))
        {
            throw new DomainException("La ciudad del recinto es obligatoria.", "venue_city_required");
        }

        if (string.IsNullOrWhiteSpace(country))
        {
            throw new DomainException("El país del recinto es obligatorio.", "venue_country_required");
        }

        return new VenueAddress(
            street.Trim(),
            city.Trim(),
            country.Trim(),
            postalCode?.Trim() ?? string.Empty);
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Street.ToUpperInvariant();
        yield return City.ToUpperInvariant();
        yield return Country.ToUpperInvariant();
        yield return PostalCode.ToUpperInvariant();
    }

    public override string ToString() => $"{Street}, {City}, {Country} ({PostalCode})";
}
