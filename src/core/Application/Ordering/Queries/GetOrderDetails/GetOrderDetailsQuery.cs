using Application.Common.Exceptions;
using Application.Common.Messaging;
using Application.Interfaces.Ordering;
using Application.Ordering.DTOs;
using AutoMapper;
using Domain.Ordering.Entities;
using FluentValidation;
using MediatR;

namespace Application.Ordering.Queries.GetOrderDetails;

public sealed record GetOrderDetailsQuery(Guid OrderId) : IQuery<OrderDto>;

public sealed class GetOrderDetailsQueryValidator : AbstractValidator<GetOrderDetailsQuery>
{
    public GetOrderDetailsQueryValidator()
    {
        RuleFor(x => x.OrderId).NotEmpty();
    }
}

public sealed class GetOrderDetailsQueryHandler : IRequestHandler<GetOrderDetailsQuery, OrderDto>
{
    private readonly IOrderRepository _orderRepository;
    private readonly IMapper _mapper;

    public GetOrderDetailsQueryHandler(IOrderRepository orderRepository, IMapper mapper)
    {
        _orderRepository = orderRepository;
        _mapper = mapper;
    }

    public async Task<OrderDto> Handle(GetOrderDetailsQuery request, CancellationToken cancellationToken)
    {
        var order = await _orderRepository.GetByIdAsync(request.OrderId, cancellationToken)
            ?? throw new NotFoundException(nameof(Order), request.OrderId);

        return _mapper.Map<OrderDto>(order);
    }
}
