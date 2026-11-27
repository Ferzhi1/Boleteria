using Application.Ordering.DTOs;
using AutoMapper;
using Domain.Ordering.Entities;

namespace Application.Ordering.Mappings;

public sealed class OrderingMappingProfile : Profile
{
    public OrderingMappingProfile()
    {
        CreateMap<Order, OrderDto>()
            .ForCtorParam("Status", opt => opt.MapFrom(src => src.Status.ToString()))
            .ForCtorParam("TotalAmount", opt => opt.MapFrom(src => src.TotalAmount.Amount))
            .ForCtorParam("Currency", opt => opt.MapFrom(src => src.TotalAmount.Currency));

        CreateMap<OrderItem, OrderItemDto>()
            .ForCtorParam("SeatDescription", opt => opt.MapFrom(src => src.SeatCoordinate.ToString()))
            .ForCtorParam("UnitPriceAmount", opt => opt.MapFrom(src => src.UnitPrice.Amount))
            .ForCtorParam("Currency", opt => opt.MapFrom(src => src.UnitPrice.Currency));
    }
}
