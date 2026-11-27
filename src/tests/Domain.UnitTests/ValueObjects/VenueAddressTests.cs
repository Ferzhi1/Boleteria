using Domain.Common;
using Domain.ValueObjects;

namespace Domain.UnitTests.ValueObjects;

public class VenueAddressTests
{
    [Fact]
    public void Create_WithValidData_Should_TrimValues()
    {
        var address = VenueAddress.Create(" Av. Principal 123 ", " Madrid ", " España ", " 28001 ");

        Assert.Equal("Av. Principal 123", address.Street);
        Assert.Equal("Madrid", address.City);
        Assert.Equal("España", address.Country);
        Assert.Equal("28001", address.PostalCode);
    }

    [Theory]
    [InlineData("", "City", "Country")]
    [InlineData("Street", "", "Country")]
    [InlineData("Street", "City", "")]
    public void Create_WithMissingRequiredField_Should_Throw(string street, string city, string country)
    {
        Assert.Throws<DomainException>(() => VenueAddress.Create(street, city, country, "00000"));
    }

    [Fact]
    public void Create_WithoutPostalCode_Should_UseEmptyString()
    {
        var address = VenueAddress.Create("Street", "City", "Country", null!);

        Assert.Equal(string.Empty, address.PostalCode);
    }
}
