using Domain.Catalog.Entities;
using Domain.Common;
using Domain.ValueObjects;

namespace Domain.UnitTests.Catalog;

public class VenueTests
{
    private static Venue CreateVenue() => Venue.Create(
        "Auditorio Nacional",
        VenueAddress.Create("Paseo de la Reforma 50", "CDMX", "México", "11560"));

    [Fact]
    public void Create_Should_SetNameAndAddress()
    {
        var venue = CreateVenue();

        Assert.Equal("Auditorio Nacional", venue.Name);
        Assert.Equal("CDMX", venue.Address.City);
        Assert.Empty(venue.Sections);
        Assert.Equal(0, venue.TotalCapacity);
    }

    [Fact]
    public void Create_WithEmptyName_Should_Throw()
    {
        Assert.Throws<DomainException>(() => Venue.Create(
            " ", VenueAddress.Create("Street", "City", "Country", "00000")));
    }

    [Fact]
    public void AddSection_Should_IncreaseTotalCapacity()
    {
        var venue = CreateVenue();

        venue.AddSection("Platea", 10, 20);
        venue.AddSection("Balcón", 5, 15);

        Assert.Equal(2, venue.Sections.Count);
        Assert.Equal(10 * 20 + 5 * 15, venue.TotalCapacity);
    }

    [Fact]
    public void AddSection_WithDuplicateName_Should_Throw()
    {
        var venue = CreateVenue();
        venue.AddSection("Platea", 10, 20);

        Assert.Throws<DomainException>(() => venue.AddSection("platea", 5, 10));
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(10, 0)]
    public void AddSection_WithInvalidDimensions_Should_Throw(int rows, int seatsPerRow)
    {
        var venue = CreateVenue();

        Assert.Throws<DomainException>(() => venue.AddSection("General", rows, seatsPerRow));
    }
}
