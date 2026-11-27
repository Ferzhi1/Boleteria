using Domain.Common;
using Domain.Identity.Events;
using Domain.ValueObjects;

namespace Domain.Identity.Entities;

public sealed class Customer : AggregateRoot<Guid>
{
    public string FirstName { get; private set; } = string.Empty;
    public string LastName { get; private set; } = string.Empty;
    public Email Email { get; private set; } = default!;
    public string PhoneNumber { get; private set; } = string.Empty;
    public bool IsActive { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    public string FullName => $"{FirstName} {LastName}".Trim();

    private Customer()
    {
    }

    private Customer(
        Guid id,
        string firstName,
        string lastName,
        Email email,
        string phoneNumber,
        DateTime createdAtUtc) : base(id)
    {
        FirstName = firstName;
        LastName = lastName;
        Email = email;
        PhoneNumber = phoneNumber;
        IsActive = true;
        CreatedAtUtc = createdAtUtc;
    }

    public static Customer Register(
        string firstName,
        string lastName,
        Email email,
        string phoneNumber,
        DateTime createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(firstName))
        {
            throw new DomainException("El nombre del cliente es obligatorio.", "first_name_required");
        }

        if (string.IsNullOrWhiteSpace(lastName))
        {
            throw new DomainException("El apellido del cliente es obligatorio.", "last_name_required");
        }

        ArgumentNullException.ThrowIfNull(email);

        var customer = new Customer(
            Guid.NewGuid(),
            firstName.Trim(),
            lastName.Trim(),
            email,
            phoneNumber?.Trim() ?? string.Empty,
            createdAtUtc);

        customer.RaiseDomainEvent(new CustomerRegisteredDomainEvent(
            customer.Id,
            customer.FullName,
            customer.Email.Value));

        return customer;
    }

    public void UpdateContactInfo(string firstName, string lastName, string phoneNumber)
    {
        if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName))
        {
            throw new DomainException("El nombre y apellido son obligatorios.", "invalid_customer_name");
        }

        FirstName = firstName.Trim();
        LastName = lastName.Trim();
        PhoneNumber = phoneNumber?.Trim() ?? string.Empty;
    }

    public void Deactivate()
    {
        IsActive = false;
    }
}
