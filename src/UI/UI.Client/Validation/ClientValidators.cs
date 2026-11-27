using FluentValidation;
using UI.Client.Contracts;

namespace UI.Client.Validation;

public sealed class RegisterCustomerModelValidator : AbstractValidator<RegisterCustomerModel>
{
    public RegisterCustomerModelValidator()
    {
        RuleFor(x => x.FirstName)
            .NotEmpty().WithMessage("El nombre es obligatorio.")
            .MaximumLength(100).WithMessage("El nombre no puede exceder los 100 caracteres.");

        RuleFor(x => x.LastName)
            .NotEmpty().WithMessage("El apellido es obligatorio.")
            .MaximumLength(100).WithMessage("El apellido no puede exceder los 100 caracteres.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("El correo electrónico es obligatorio.")
            .EmailAddress().WithMessage("Ingresa un correo electrónico válido.")
            .MaximumLength(254).WithMessage("El correo no puede exceder los 254 caracteres.");

        RuleFor(x => x.PhoneNumber)
            .MaximumLength(30).WithMessage("El teléfono no puede exceder los 30 caracteres.");
    }
}

public sealed class PaymentFormModelValidator : AbstractValidator<PaymentFormModel>
{
    public PaymentFormModelValidator()
    {
        RuleFor(x => x.PaymentMethodToken)
            .NotEmpty().WithMessage("El token de método de pago es obligatorio.")
            .MaximumLength(500).WithMessage("El token de pago no puede exceder los 500 caracteres.");
    }
}

public sealed class HoldSeatsRequestValidator : AbstractValidator<HoldSeatsRequestModel>
{
    public const int MaxSeatsPerHold = 8;

    public HoldSeatsRequestValidator()
    {
        RuleFor(x => x.ConcertId).NotEmpty();
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.SeatIds)
            .NotEmpty().WithMessage("Debes seleccionar al menos un asiento.")
            .Must(ids => ids.Count <= MaxSeatsPerHold)
            .WithMessage($"No se pueden reservar más de {MaxSeatsPerHold} asientos por operación.");
        RuleForEach(x => x.SeatIds).NotEmpty();
    }
}
