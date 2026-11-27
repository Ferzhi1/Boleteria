using Application.Catalog.DTOs;
using Application.Common.Exceptions;
using Application.Common.Messaging;
using Application.Interfaces.Catalog;
using AutoMapper;
using Domain.Catalog.Entities;
using FluentValidation;
using MediatR;

namespace Application.Catalog.Queries.GetConcertById;

public sealed record GetConcertByIdQuery(Guid ConcertId) : IQuery<ConcertDto>;

public sealed class GetConcertByIdQueryValidator : AbstractValidator<GetConcertByIdQuery>
{
    public GetConcertByIdQueryValidator()
    {
        RuleFor(x => x.ConcertId).NotEmpty();
    }
}

public sealed class GetConcertByIdQueryHandler : IRequestHandler<GetConcertByIdQuery, ConcertDto>
{
    private readonly IConcertRepository _concertRepository;
    private readonly IMapper _mapper;

    public GetConcertByIdQueryHandler(IConcertRepository concertRepository, IMapper mapper)
    {
        _concertRepository = concertRepository;
        _mapper = mapper;
    }

    public async Task<ConcertDto> Handle(GetConcertByIdQuery request, CancellationToken cancellationToken)
    {
        var concert = await _concertRepository.GetByIdAsync(request.ConcertId, cancellationToken)
            ?? throw new NotFoundException(nameof(Concert), request.ConcertId);

        return _mapper.Map<ConcertDto>(concert);
    }
}
