using Application.Catalog.DTOs;
using Application.Common.Messaging;
using Application.Interfaces;
using Application.Interfaces.Catalog;
using AutoMapper;
using MediatR;

namespace Application.Catalog.Queries.GetUpcomingConcerts;

public sealed record GetUpcomingConcertsQuery : IQuery<IReadOnlyList<ConcertDto>>;

public sealed class GetUpcomingConcertsQueryHandler
    : IRequestHandler<GetUpcomingConcertsQuery, IReadOnlyList<ConcertDto>>
{
    private readonly IConcertRepository _concertRepository;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IMapper _mapper;

    public GetUpcomingConcertsQueryHandler(
        IConcertRepository concertRepository,
        IDateTimeProvider dateTimeProvider,
        IMapper mapper)
    {
        _concertRepository = concertRepository;
        _dateTimeProvider = dateTimeProvider;
        _mapper = mapper;
    }

    public async Task<IReadOnlyList<ConcertDto>> Handle(
        GetUpcomingConcertsQuery request, CancellationToken cancellationToken)
    {
        var concerts = await _concertRepository.GetUpcomingAsync(_dateTimeProvider.UtcNow, cancellationToken);
        return _mapper.Map<IReadOnlyList<ConcertDto>>(concerts);
    }
}
