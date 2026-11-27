using System.Text.RegularExpressions;
using Domain.Common;

namespace Domain.ValueObjects;

public sealed partial class Email : ValueObject
{
    public string Value { get; private set; } = string.Empty;

    private Email()
    {
    }

    private Email(string value)
    {
        Value = value;
    }

    public static Email Create(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new DomainException("El correo electrónico es obligatorio.", "email_required");
        }

        var normalized = email.Trim().ToLowerInvariant();
        if (!EmailRegex().IsMatch(normalized))
        {
            throw new DomainException("El formato del correo electrónico no es válido.", "invalid_email_format");
        }

        return new Email(normalized);
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled | RegexOptions.CultureInvariant)]
    private static partial Regex EmailRegex();
}
