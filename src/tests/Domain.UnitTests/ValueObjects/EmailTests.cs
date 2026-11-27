using Domain.Common;
using Domain.ValueObjects;

namespace Domain.UnitTests.ValueObjects;

public class EmailTests
{
    [Theory]
    [InlineData("john@example.com")]
    [InlineData("  JANE.DOE@Example.COM  ")]
    public void Create_WithValidEmail_Should_Normalize(string input)
    {
        var email = Email.Create(input);

        Assert.Equal(input.Trim().ToLowerInvariant(), email.Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("plainaddress")]
    [InlineData("missing@domain")]
    [InlineData("@nodomain.com")]
    [InlineData("spaces in@mail.com")]
    public void Create_WithInvalidEmail_Should_Throw(string input)
    {
        Assert.Throws<DomainException>(() => Email.Create(input));
    }

    [Fact]
    public void SameNormalizedEmails_Should_BeEqual()
    {
        Assert.Equal(Email.Create("Test@Mail.com"), Email.Create("test@mail.com"));
    }
}
