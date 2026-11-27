using Application.Common.Exceptions;
using Application.Common.Messaging;
using Application.Interfaces.Catalog;
using Application.Interfaces.Ticketing;
using Application.Ticketing.DTOs;
using AutoMapper;
using Domain.Catalog.Entities;
using FluentValidation;
using MediatR;

namespace Application.Ticketing.Queries.GetConcertSeats;

public sealed record GetConcertSeatsQuery(Guid ConcertId) : IQuery<IReadOnlyList<SeatDto>>;

public sealed class GetConcertSeatsQueryValidator : AbstractValidator<GetConcertSeatsQuery>
{
    public GetConcertSeatsQueryValidator()
    {
        RuleFor(x => x.ConcertId).NotEmpty();
    }
}

public sealed class GetConcertSeatsQueryHandler : IRequestHandler<GetConcertSeatsQuery, IReadOnlyList<SeatDto>>
{
    private readonly IConcertRepository _concertRepository;
    private readonly ISeatRepository _seatRepository;
    private readonly IMapper _mapper;

    public GetConcertSeatsQueryHandler(
        IConcertRepository concertRepository,
        ISeatRepository seatRepository,
        IMapper mapper)
    {
        _concertRepository = concertRepository;
        _seatRepository = seatRepository;
        _mapper = mapper;
    }

    public async Task<IReadOnlyList<SeatDto>> Handle(
        GetConcertSeatsQuery request, CancellationToken cancellationToken)
    {
        _ = await _concertRepository.GetByIdAsync(request.ConcertId, cancellationToken)
            ?? throw new NotFoundException(nameof(Concert), request.ConcertId);

        var seats = await _seatRepository.GetByConcertAsync(request.ConcertId, cancellationToken);
        return _mapper.Map<IReadOnlyList<SeatDto>>(seats);
    }
}
