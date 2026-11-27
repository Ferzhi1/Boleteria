using Application.Catalog.DTOs;
using AutoMapper;
using Domain.Catalog.Entities;

namespace Application.Catalog.Mappings;

public sealed class CatalogMappingProfile : Profile
{
    public CatalogMappingProfile()
    {
        CreateMap<Concert, ConcertDto>()
            .ForCtorParam("Status", opt => opt.MapFrom(src => src.Status.ToString()));

        CreateMap<TicketTier, TicketTierDto>()
            .ForCtorParam("PriceAmount", opt => opt.MapFrom(src => src.Price.Amount))
            .ForCtorParam("Currency", opt => opt.MapFrom(src => src.Price.Currency));
    }
}
