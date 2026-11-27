using Domain.Common;
using Domain.Identity.Entities;
using Domain.Identity.Events;
using Domain.ValueObjects;

namespace Domain.UnitTests.Identity;

public class CustomerTests
{
    private static readonly DateTime NowUtc = new(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);

    private static Customer RegisterCustomer() => Customer.Register(
        "Ana",
        "García",
        Email.Create("ana.garcia@example.com"),
        "+52 555 123 4567",
        NowUtc);

    [Fact]
    public void Register_Should_CreateActiveCustomer_And_RaiseEvent()
    {
        var customer = RegisterCustomer();

        Assert.True(customer.IsActive);
        Assert.Equal("Ana García", customer.FullName);
        Assert.Equal("ana.garcia@example.com", customer.Email.Value);
        Assert.Contains(customer.DomainEvents, e => e is CustomerRegisteredDomainEvent);
    }

    [Theory]
    [InlineData("", "García")]
    [InlineData("Ana", "")]
    public void Register_WithMissingName_Should_Throw(string firstName, string lastName)
    {
        Assert.Throws<DomainException>(() => Customer.Register(
            firstName, lastName, Email.Create("a@b.com"), "", NowUtc));
    }

    [Fact]
    public void UpdateContactInfo_Should_ChangeValues()
    {
        var customer = RegisterCustomer();

        customer.UpdateContactInfo("Ana María", "López", "555-0000");

        Assert.Equal("Ana María López", customer.FullName);
        Assert.Equal("555-0000", customer.PhoneNumber);
    }

    [Fact]
    public void UpdateContactInfo_WithEmptyName_Should_Throw()
    {
        var customer = RegisterCustomer();

        Assert.Throws<DomainException>(() => customer.UpdateContactInfo("", "López", ""));
    }

    [Fact]
    public void Deactivate_Should_SetInactive()
    {
        var customer = RegisterCustomer();

        customer.Deactivate();

        Assert.False(customer.IsActive);
    }
}
