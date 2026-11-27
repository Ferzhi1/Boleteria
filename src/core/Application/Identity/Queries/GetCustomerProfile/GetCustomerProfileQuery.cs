using Application.Common.Exceptions;
using Application.Common.Messaging;
using Application.Identity.DTOs;
using Application.Interfaces.Identity;
using AutoMapper;
using Domain.Identity.Entities;
using FluentValidation;
using MediatR;

namespace Application.Identity.Queries.GetCustomerProfile;

public sealed record GetCustomerProfileQuery(Guid CustomerId) : IQuery<CustomerDto>;

public sealed class GetCustomerProfileQueryValidator : AbstractValidator<GetCustomerProfileQuery>
{
    public GetCustomerProfileQueryValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty();
    }
}

public sealed class GetCustomerProfileQueryHandler : IRequestHandler<GetCustomerProfileQuery, CustomerDto>
{
    private readonly ICustomerRepository _customerRepository;
    private readonly IMapper _mapper;

    public GetCustomerProfileQueryHandler(ICustomerRepository customerRepository, IMapper mapper)
    {
        _customerRepository = customerRepository;
        _mapper = mapper;
    }

    public async Task<CustomerDto> Handle(GetCustomerProfileQuery request, CancellationToken cancellationToken)
    {
        var customer = await _customerRepository.GetByIdAsync(request.CustomerId, cancellationToken)
            ?? throw new NotFoundException(nameof(Customer), request.CustomerId);

        return _mapper.Map<CustomerDto>(customer);
    }
}
