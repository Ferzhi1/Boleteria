using Application.Common.Exceptions;
using Application.Common.Messaging;
using Application.Interfaces;
using Application.Interfaces.Catalog;
using Domain.Catalog.Entities;
using FluentValidation;
using MediatR;

namespace Application.Catalog.Commands.PublishConcert;

public sealed record PublishConcertCommand(Guid ConcertId) : ICommand;

public sealed class PublishConcertCommandValidator : AbstractValidator<PublishConcertCommand>
{
    public PublishConcertCommandValidator()
    {
        RuleFor(x => x.ConcertId).NotEmpty();
    }
}

public sealed class PublishConcertCommandHandler : IRequestHandler<PublishConcertCommand, Unit>
{
    private readonly IConcertRepository _concertRepository;
    private readonly IUnitOfWork _unitOfWork;

    public PublishConcertCommandHandler(IConcertRepository concertRepository, IUnitOfWork unitOfWork)
    {
        _concertRepository = concertRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Unit> Handle(PublishConcertCommand request, CancellationToken cancellationToken)
    {
        var concert = await _concertRepository.GetByIdAsync(request.ConcertId, cancellationToken)
            ?? throw new NotFoundException(nameof(Concert), request.ConcertId);

        concert.Publish();

        _concertRepository.Update(concert);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
