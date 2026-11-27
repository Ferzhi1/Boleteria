using Application.Common.Behaviors;
using Application.Common.Exceptions;
using Application.Identity.Commands.RegisterCustomer;
using FluentValidation;
using MediatR;

namespace Application.UnitTests.Common;

public class ValidationBehaviorTests
{
    private static RegisterCustomerCommand ValidCommand() =>
        new("Ana", "García", "ana@example.com", "555-1234");

    [Fact]
    public async Task Handle_WithoutValidators_Should_CallNext()
    {
        var behavior = new ValidationBehavior<RegisterCustomerCommand, Guid>([]);
        var expected = Guid.NewGuid();

        var result = await behavior.Handle(
            ValidCommand(), _ => Task.FromResult(expected), CancellationToken.None);

        Assert.Equal(expected, result);
    }

    [Fact]
    public async Task Handle_WithValidRequest_Should_CallNext()
    {
        var behavior = new ValidationBehavior<RegisterCustomerCommand, Guid>(
            [new RegisterCustomerCommandValidator()]);
        var expected = Guid.NewGuid();

        var result = await behavior.Handle(
            ValidCommand(), _ => Task.FromResult(expected), CancellationToken.None);

        Assert.Equal(expected, result);
    }

    [Fact]
    public async Task Handle_WithInvalidRequest_Should_Throw_AndNotCallNext()
    {
        var behavior = new ValidationBehavior<RegisterCustomerCommand, Guid>(
            [new RegisterCustomerCommandValidator()]);
        var nextCalled = false;
        var invalid = new RegisterCustomerCommand("", "", "not-an-email", "");

        var exception = await Assert.ThrowsAsync<ApplicationValidationException>(() =>
            behavior.Handle(invalid, _ =>
            {
                nextCalled = true;
                return Task.FromResult(Guid.NewGuid());
            }, CancellationToken.None));

        Assert.False(nextCalled);
        Assert.Contains("FirstName", exception.Errors.Keys);
        Assert.Contains("LastName", exception.Errors.Keys);
        Assert.Contains("Email", exception.Errors.Keys);
    }

    [Fact]
    public async Task Handle_Should_AggregateErrorsFromMultipleValidators()
    {
        var extraValidator = new InlineValidator<RegisterCustomerCommand>();
        extraValidator.RuleFor(x => x.PhoneNumber)
            .Must(_ => false)
            .WithMessage("Teléfono bloqueado.");

        var behavior = new ValidationBehavior<RegisterCustomerCommand, Guid>(
            [new RegisterCustomerCommandValidator(), extraValidator]);
        var invalid = new RegisterCustomerCommand("", "García", "ana@example.com", "555");

        var exception = await Assert.ThrowsAsync<ApplicationValidationException>(() =>
            behavior.Handle(invalid, _ => Task.FromResult(Guid.NewGuid()), CancellationToken.None));

        Assert.Contains("FirstName", exception.Errors.Keys);
        Assert.Contains("PhoneNumber", exception.Errors.Keys);
    }
}
