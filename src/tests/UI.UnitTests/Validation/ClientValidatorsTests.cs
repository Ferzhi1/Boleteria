using UI.Client.Contracts;
using UI.Client.Validation;

namespace UI.UnitTests.Validation;

public sealed class ClientValidatorsTests
{
    [Fact]
    public void RegisterCustomerModelValidator_WithValidModel_ReturnsValid()
    {
        // Arrange
        var validator = new RegisterCustomerModelValidator();
        var model = new RegisterCustomerModel
        {
            FirstName = "Sofía",
            LastName = "Castro",
            Email = "sofia.castro@ejemplo.com",
            PhoneNumber = "+525512345678"
        };

        // Act
        var result = validator.Validate(model);

        // Assert
        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }

    [Theory]
    [InlineData("", "Castro", "sofia@ejemplo.com", "555", "FirstName")]
    [InlineData("Sofía", "", "sofia@ejemplo.com", "555", "LastName")]
    [InlineData("Sofía", "Castro", "", "555", "Email")]
    [InlineData("Sofía", "Castro", "correo-sin-arroba", "555", "Email")]
    public void RegisterCustomerModelValidator_WithInvalidFields_ReturnsValidationErrors(
        string firstName,
        string lastName,
        string email,
        string phone,
        string expectedProperty)
    {
        // Arrange
        var validator = new RegisterCustomerModelValidator();
        var model = new RegisterCustomerModel
        {
            FirstName = firstName,
            LastName = lastName,
            Email = email,
            PhoneNumber = phone
        };

        // Act
        var result = validator.Validate(model);

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == expectedProperty);
    }

    [Fact]
    public void RegisterCustomerModelValidator_WhenPhoneExceedsMaxLength_ReturnsError()
    {
        // Arrange
        var validator = new RegisterCustomerModelValidator();
        var model = new RegisterCustomerModel
        {
            FirstName = "Sofía",
            LastName = "Castro",
            Email = "sofia@ejemplo.com",
            PhoneNumber = new string('9', 31)
        };

        // Act
        var result = validator.Validate(model);

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(RegisterCustomerModel.PhoneNumber));
    }

    [Fact]
    public void PaymentFormModelValidator_WithValidToken_ReturnsValid()
    {
        // Arrange
        var validator = new PaymentFormModelValidator();
        var model = new PaymentFormModel { PaymentMethodToken = "tok_visa_dev" };

        // Act
        var result = validator.Validate(model);

        // Assert
        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void PaymentFormModelValidator_WithEmptyToken_ReturnsInvalid(string token)
    {
        // Arrange
        var validator = new PaymentFormModelValidator();
        var model = new PaymentFormModel { PaymentMethodToken = token };

        // Act
        var result = validator.Validate(model);

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(PaymentFormModel.PaymentMethodToken));
    }

    [Fact]
    public void PaymentFormModelValidator_WhenTokenExceedsMaxLength_ReturnsInvalid()
    {
        // Arrange
        var validator = new PaymentFormModelValidator();
        var model = new PaymentFormModel { PaymentMethodToken = new string('x', 501) };

        // Act
        var result = validator.Validate(model);

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(PaymentFormModel.PaymentMethodToken));
    }
}
