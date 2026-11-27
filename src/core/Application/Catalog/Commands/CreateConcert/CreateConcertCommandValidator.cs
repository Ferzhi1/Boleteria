using FluentValidation;

namespace Application.Catalog.Commands.CreateConcert;

public sealed class CreateConcertCommandValidator : AbstractValidator<CreateConcertCommand>
{
    public CreateConcertCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.ArtistName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.EventDateUtc).NotEmpty();
        RuleFor(x => x.VenueId).NotEmpty();

        RuleFor(x => x.Tiers).NotEmpty().WithMessage("El concierto debe incluir al menos una categoría de boleto.");
        RuleForEach(x => x.Tiers).ChildRules(tier =>
        {
            tier.RuleFor(t => t.Name).NotEmpty().MaximumLength(100);
            tier.RuleFor(t => t.PriceAmount).GreaterThanOrEqualTo(0);
            tier.RuleFor(t => t.Currency).NotEmpty().Length(3);
            tier.RuleFor(t => t.AllocatedCapacity).GreaterThan(0);
        });
    }
}
