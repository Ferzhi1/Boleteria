using Domain.Common;
using Domain.ValueObjects;

namespace Domain.UnitTests.ValueObjects;

public class SeatCoordinateTests
{
    [Fact]
    public void Create_Should_NormalizeValues()
    {
        var seat = SeatCoordinate.Create(" vip ", " a ", 5);

        Assert.Equal("vip", seat.SectionName);
        Assert.Equal("A", seat.Row);
        Assert.Equal(5, seat.SeatNumber);
    }

    [Theory]
    [InlineData("", "A", 1)]
    [InlineData("VIP", "", 1)]
    [InlineData("VIP", "A", 0)]
    [InlineData("VIP", "A", -3)]
    public void Create_WithInvalidData_Should_Throw(string section, string row, int number)
    {
        Assert.Throws<DomainException>(() => SeatCoordinate.Create(section, row, number));
    }

    [Fact]
    public void Coordinates_IgnoringSectionCase_Should_BeEqual()
    {
        var first = SeatCoordinate.Create("VIP", "A", 1);
        var second = SeatCoordinate.Create("vip", "a", 1);

        Assert.Equal(first, second);
    }
}
