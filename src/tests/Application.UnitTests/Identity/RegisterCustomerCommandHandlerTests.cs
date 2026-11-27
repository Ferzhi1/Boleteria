using Application.Common.Exceptions;
using Application.Identity.Commands.RegisterCustomer;
using Application.Interfaces;
using Application.Interfaces.Identity;
using Domain.Common;
using Domain.Identity.Entities;
using Domain.ValueObjects;
using FluentValidation.TestHelper;
using NSubstitute;

namespace Application.UnitTests.Identity;

public class RegisterCustomerCommandHandlerTests
{
    private readonly ICustomerRepository _customerRepository = Substitute.For<ICustomerRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly RegisterCustomerCommandHandler _handler;

    public RegisterCustomerCommandHandlerTests()
    {
        _handler = new RegisterCustomerCommandHandler(
            _customerRepository, _unitOfWork, TestHelpers.CreateClock());
    }

    private static RegisterCustomerCommand ValidCommand() =>
        new("Ana", "García", "Ana@Example.com", "555-1234");

    [Fact]
    public async Task Handle_WithNewEmail_Should_RegisterCustomer()
    {
        _customerRepository.ExistsByEmailAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(false);
        Customer? saved = null;
        await _customerRepository.AddAsync(Arg.Do<Customer>(c => saved = c), Arg.Any<CancellationToken>());

        var customerId = await _handler.Handle(ValidCommand(), CancellationToken.None);

        Assert.NotEqual(Guid.Empty, customerId);
        Assert.Equal("ana@example.com", saved!.Email.Value);
        Assert.Equal("Ana García", saved.FullName);
        Assert.True(saved.IsActive);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WithDuplicateEmail_Should_ThrowDomainException()
    {
        _customerRepository.ExistsByEmailAsync("ana@example.com", Arg.Any<CancellationToken>())
            .Returns(true);

        await Assert.ThrowsAsync<DomainException>(() =>
            _handler.Handle(ValidCommand(), CancellationToken.None));

        await _customerRepository.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
    }

    [Fact]
    public async Task Handle_WithInvalidEmail_Should_ThrowDomainException()
    {
        await Assert.ThrowsAsync<DomainException>(() =>
            _handler.Handle(ValidCommand() with { Email = "no-es-email" }, CancellationToken.None));
    }

    [Fact]
    public void Validator_WithValidCommand_Should_Pass()
    {
        var result = new RegisterCustomerCommandValidator().TestValidate(ValidCommand());

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("")]
    [InlineData("correo-invalido")]
    public void Validator_WithInvalidEmail_Should_Fail(string email)
    {
        new RegisterCustomerCommandValidator()
            .TestValidate(ValidCommand() with { Email = email })
            .ShouldHaveValidationErrorFor(x => x.Email);
    }

    [Fact]
    public void Validator_WithEmptyNames_Should_Fail()
    {
        var result = new RegisterCustomerCommandValidator()
            .TestValidate(ValidCommand() with { FirstName = "", LastName = "" });

        result.ShouldHaveValidationErrorFor(x => x.FirstName);
        result.ShouldHaveValidationErrorFor(x => x.LastName);
    }
}
