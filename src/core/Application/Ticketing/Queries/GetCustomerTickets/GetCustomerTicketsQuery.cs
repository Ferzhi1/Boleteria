using Application.Common.Messaging;
using Application.Interfaces.Ticketing;
using Application.Ticketing.DTOs;
using AutoMapper;
using FluentValidation;
using MediatR;

namespace Application.Ticketing.Queries.GetCustomerTickets;

public sealed record GetCustomerTicketsQuery(Guid CustomerId) : IQuery<IReadOnlyList<TicketDto>>;

public sealed class GetCustomerTicketsQueryValidator : AbstractValidator<GetCustomerTicketsQuery>
{
    public GetCustomerTicketsQueryValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty();
    }
}

public sealed class GetCustomerTicketsQueryHandler
    : IRequestHandler<GetCustomerTicketsQuery, IReadOnlyList<TicketDto>>
{
    private readonly ITicketRepository _ticketRepository;
    private readonly IMapper _mapper;

    public GetCustomerTicketsQueryHandler(ITicketRepository ticketRepository, IMapper mapper)
    {
        _ticketRepository = ticketRepository;
        _mapper = mapper;
    }

    public async Task<IReadOnlyList<TicketDto>> Handle(
        GetCustomerTicketsQuery request, CancellationToken cancellationToken)
    {
        var tickets = await _ticketRepository.GetByCustomerAsync(request.CustomerId, cancellationToken);
        return _mapper.Map<IReadOnlyList<TicketDto>>(tickets);
    }
}
