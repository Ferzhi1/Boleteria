using Application.Common.Messaging;
using Application.Interfaces;
using Application.Interfaces.Identity;
using Domain.Common;
using Domain.Identity.Entities;
using Domain.ValueObjects;
using FluentValidation;
using MediatR;

namespace Application.Identity.Commands.RegisterCustomer;

public sealed record RegisterCustomerCommand(
    string FirstName,
    string LastName,
    string Email,
    string PhoneNumber) : ICommand<Guid>;

public sealed class RegisterCustomerCommandValidator : AbstractValidator<RegisterCustomerCommand>
{
    public RegisterCustomerCommandValidator()
    {
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(254);
        RuleFor(x => x.PhoneNumber).MaximumLength(30);
    }
}

public sealed class RegisterCustomerCommandHandler : IRequestHandler<RegisterCustomerCommand, Guid>
{
    private readonly ICustomerRepository _customerRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;

    public RegisterCustomerCommandHandler(
        ICustomerRepository customerRepository,
        IUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider)
    {
        _customerRepository = customerRepository;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Guid> Handle(RegisterCustomerCommand request, CancellationToken cancellationToken)
    {
        var email = Email.Create(request.Email);

        if (await _customerRepository.ExistsByEmailAsync(email.Value, cancellationToken))
        {
            throw new DomainException("Ya existe un cliente registrado con ese correo electrónico.", "duplicate_customer_email");
        }

        var customer = Customer.Register(
            request.FirstName,
            request.LastName,
            email,
            request.PhoneNumber,
            _dateTimeProvider.UtcNow);

        await _customerRepository.AddAsync(customer, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return customer.Id;
    }
}
