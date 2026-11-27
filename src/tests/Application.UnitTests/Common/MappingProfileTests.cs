using Application.Catalog.Mappings;
using Application.Identity.Mappings;
using Application.Ordering.Mappings;
using Application.Ticketing.Mappings;
using AutoMapper;
using Microsoft.Extensions.Logging.Abstractions;

namespace Application.UnitTests.Common;

public class MappingProfileTests
{
    [Fact]
    public void AllProfiles_Should_HaveValidConfiguration()
    {
        var config = new MapperConfiguration(cfg =>
        {
            cfg.AddProfile<CatalogMappingProfile>();
            cfg.AddProfile<TicketingMappingProfile>();
            cfg.AddProfile<OrderingMappingProfile>();
            cfg.AddProfile<IdentityMappingProfile>();
        }, NullLoggerFactory.Instance);

        config.AssertConfigurationIsValid();
    }
}
