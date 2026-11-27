using Application.Catalog.Mappings;
using Application.Identity.Mappings;
using Application.Interfaces;
using Application.Ordering.Mappings;
using Application.Ticketing.Mappings;
using AutoMapper;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace Application.UnitTests;

public static class TestHelpers
{
    public static readonly DateTime NowUtc = new(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);

    public static IMapper CreateMapper()
    {
        var config = new MapperConfiguration(cfg =>
        {
            cfg.AddProfile<CatalogMappingProfile>();
            cfg.AddProfile<TicketingMappingProfile>();
            cfg.AddProfile<OrderingMappingProfile>();
            cfg.AddProfile<IdentityMappingProfile>();
        }, NullLoggerFactory.Instance);

        return config.CreateMapper();
    }

    public static IDateTimeProvider CreateClock(DateTime? now = null)
    {
        var clock = Substitute.For<IDateTimeProvider>();
        clock.UtcNow.Returns(now ?? NowUtc);
        return clock;
    }
}
