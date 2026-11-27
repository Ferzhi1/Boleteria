using Bunit;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using UI.Client.Contracts;
using UI.Client.Pages;
using UI.Client.Services;
using UI.Client.Validation;

namespace UI.UnitTests.Pages;

public sealed class CustomerRegisterTests : BunitContext
{
    [Fact]
    public void SubmitForm_WithValidCustomer_RegistersLoadsProfileAndActivatesCustomer()
    {
        // Arrange
        var customerId = Guid.NewGuid();
        var profile = new CustomerDto(
            customerId,
            "Lucía",
            "Mendoza",
            "Lucía Mendoza",
            "lucia@ejemplo.com",
            "+525512345678",
            true);

        var apiClient = Substitute.For<IConcertTicketingApiClient>();
        apiClient.RegisterCustomerAsync(Arg.Any<RegisterCustomerModel>(), Arg.Any<CancellationToken>())
            .Returns(customerId);
        apiClient.GetCustomerProfileAsync(customerId, Arg.Any<CancellationToken>())
            .Returns(profile);

        var state = new BookingStateContainer();

        Services.AddSingleton(apiClient);
        Services.AddSingleton(state);
        Services.AddScoped<IValidator<RegisterCustomerModel>, RegisterCustomerModelValidator>();

        var cut = Render<CustomerRegister>();

        // Act
        cut.Find("#firstName").Change("Lucía");
        cut.Find("#lastName").Change("Mendoza");
        cut.Find("#email").Change("lucia@ejemplo.com");
        cut.Find("#phoneNumber").Change("+525512345678");
        cut.Find("form").Submit();

        // Assert
        apiClient.Received(1).RegisterCustomerAsync(
            Arg.Is<RegisterCustomerModel>(m =>
                m.FirstName == "Lucía"
                && m.LastName == "Mendoza"
                && m.Email == "lucia@ejemplo.com"),
            Arg.Any<CancellationToken>());
        Assert.Equal(profile, state.CurrentCustomer);
        Assert.Contains("Cliente activo: Lucía Mendoza", cut.Markup);
    }

    [Fact]
    public void SubmitForm_WithInvalidClientFields_DisplaysValidationMessagesWithoutCallingApi()
    {
        // Arrange
        var apiClient = Substitute.For<IConcertTicketingApiClient>();
        Services.AddSingleton(apiClient);
        Services.AddSingleton(new BookingStateContainer());
        Services.AddScoped<IValidator<RegisterCustomerModel>, RegisterCustomerModelValidator>();

        var cut = Render<CustomerRegister>();

        // Act
        cut.Find("#email").Change("correo-invalido");
        cut.Find("form").Submit();

        // Assert
        apiClient.DidNotReceiveWithAnyArgs().RegisterCustomerAsync(default!, default);
        Assert.Contains("El nombre es obligatorio.", cut.Markup);
        Assert.Contains("Ingresa un correo electrónico válido.", cut.Markup);
    }

    [Fact]
    public void SubmitForm_WhenServerReturns409DuplicateEmail_DisplaysServerErrorAlert()
    {
        // Arrange
        var apiClient = Substitute.For<IConcertTicketingApiClient>();
        apiClient.RegisterCustomerAsync(Arg.Any<RegisterCustomerModel>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new ApiException(
                409,
                "Conflicto de regla de negocio",
                "Ya existe un cliente registrado con ese correo electrónico.",
                "duplicate_customer_email"));

        Services.AddSingleton(apiClient);
        Services.AddSingleton(new BookingStateContainer());
        Services.AddScoped<IValidator<RegisterCustomerModel>, RegisterCustomerModelValidator>();

        var cut = Render<CustomerRegister>();

        // Act
        cut.Find("#firstName").Change("Carlos");
        cut.Find("#lastName").Change("Ruiz");
        cut.Find("#email").Change("duplicado@ejemplo.com");
        cut.Find("form").Submit();

        // Assert
        var alert = cut.Find("[role='alert']");
        Assert.Contains("Ya existe un cliente registrado con ese correo electrónico.", alert.TextContent);
    }
}
