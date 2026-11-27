using Application.Ticketing.DTOs;
using AutoMapper;
using Domain.Ticketing.Entities;

namespace Application.Ticketing.Mappings;

public sealed class TicketingMappingProfile : Profile
{
    public TicketingMappingProfile()
    {
        CreateMap<SeatHold, SeatHoldDto>()
            .ForCtorParam("Status", opt => opt.MapFrom(src => src.Status.ToString()));

        CreateMap<Ticket, TicketDto>()
            .ForCtorParam("SeatDescription", opt => opt.MapFrom(src => src.SeatCoordinate.ToString()))
            .ForCtorParam("PriceAmount", opt => opt.MapFrom(src => src.PricePaid.Amount))
            .ForCtorParam("Currency", opt => opt.MapFrom(src => src.PricePaid.Currency))
            .ForCtorParam("Status", opt => opt.MapFrom(src => src.Status.ToString()));

        CreateMap<ConcertSeat, SeatDto>()
            .ForCtorParam("SeatDescription", opt => opt.MapFrom(src => src.Coordinate.ToString()))
            .ForCtorParam("PriceAmount", opt => opt.MapFrom(src => src.Price.Amount))
            .ForCtorParam("Currency", opt => opt.MapFrom(src => src.Price.Currency))
            .ForCtorParam("Status", opt => opt.MapFrom(src => src.Status.ToString()));
    }
}
