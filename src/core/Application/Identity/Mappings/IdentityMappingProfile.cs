using Application.Identity.DTOs;
using AutoMapper;
using Domain.Identity.Entities;

namespace Application.Identity.Mappings;

public sealed class IdentityMappingProfile : Profile
{
    public IdentityMappingProfile()
    {
        CreateMap<Customer, CustomerDto>()
            .ForCtorParam("Email", opt => opt.MapFrom(src => src.Email.Value));
    }
}
