using Application.Common.Exceptions;
using Application.Interfaces;
using Application.Interfaces.Catalog;
using Domain.Catalog.Entities;
using Domain.ValueObjects;
using MediatR;

namespace Application.Catalog.Commands.CreateConcert;

public sealed class CreateConcertCommandHandler : IRequestHandler<CreateConcertCommand, Guid>
{
    private readonly IConcertRepository _concertRepository;
    private readonly IVenueRepository _venueRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;

    public CreateConcertCommandHandler(
        IConcertRepository concertRepository,
        IVenueRepository venueRepository,
        IUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider)
    {
        _concertRepository = concertRepository;
        _venueRepository = venueRepository;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Guid> Handle(CreateConcertCommand request, CancellationToken cancellationToken)
    {
        _ = await _venueRepository.GetByIdAsync(request.VenueId, cancellationToken)
            ?? throw new NotFoundException(nameof(Venue), request.VenueId);

        var concert = Concert.Create(
            request.Title,
            request.ArtistName,
            request.Description,
            request.EventDateUtc,
            request.VenueId,
            _dateTimeProvider.UtcNow);

        foreach (var tier in request.Tiers)
        {
            concert.AddTicketTier(
                tier.Name,
                Money.Create(tier.PriceAmount, tier.Currency),
                tier.AllocatedCapacity);
        }

        await _concertRepository.AddAsync(concert, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return concert.Id;
    }
}
