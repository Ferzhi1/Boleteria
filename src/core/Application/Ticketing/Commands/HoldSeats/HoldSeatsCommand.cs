using Application.Common.Messaging;
using Application.Ticketing.DTOs;
using FluentValidation;

namespace Application.Ticketing.Commands.HoldSeats;

public sealed record HoldSeatsCommand(
    Guid ConcertId,
    Guid CustomerId,
    IReadOnlyList<Guid> SeatIds) : ICommand<SeatHoldDto>;

public sealed class HoldSeatsCommandValidator : AbstractValidator<HoldSeatsCommand>
{
    public HoldSeatsCommandValidator()
    {
        RuleFor(x => x.ConcertId).NotEmpty();
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.SeatIds)
            .NotEmpty()
            .Must(ids => ids.Count <= Domain.Ticketing.Entities.SeatHold.MaxSeatsPerHold)
            .WithMessage($"No se pueden reservar más de {Domain.Ticketing.Entities.SeatHold.MaxSeatsPerHold} asientos por operación.");
        RuleForEach(x => x.SeatIds).NotEmpty();
    }
}
