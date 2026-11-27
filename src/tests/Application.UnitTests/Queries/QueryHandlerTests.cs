using Application.Catalog.Queries.GetUpcomingConcerts;
using Application.Common.Exceptions;
using Application.Identity.Queries.GetCustomerProfile;
using Application.Interfaces.Catalog;
using Application.Interfaces.Identity;
using Application.Interfaces.Ordering;
using Application.Interfaces.Ticketing;
using Application.Ordering.Queries.GetOrderDetails;
using Application.Ticketing.Queries.GetCustomerTickets;
using Domain.Catalog.Entities;
using Domain.Identity.Entities;
using Domain.Ordering.Entities;
using Domain.Ticketing.Entities;
using Domain.ValueObjects;
using NSubstitute;

namespace Application.UnitTests.Queries;

public class QueryHandlerTests
{
    private readonly IMapperFixture _mapper = new();

    private sealed class IMapperFixture
    {
        public AutoMapper.IMapper Instance { get; } = TestHelpers.CreateMapper();
    }

    [Fact]
    public async Task GetUpcomingConcerts_Should_MapEntitiesToDtos()
    {
        var repository = Substitute.For<IConcertRepository>();
        var concert = Concert.Create(
            "Jazz Night", "Quartet", "", TestHelpers.NowUtc.AddMonths(1), Guid.NewGuid(), TestHelpers.NowUtc);
        concert.AddTicketTier("General", Money.Create(35m, "EUR"), 50);
        repository.GetUpcomingAsync(TestHelpers.NowUtc, Arg.Any<CancellationToken>())
            .Returns(new List<Concert> { concert });
        var handler = new GetUpcomingConcertsQueryHandler(repository, TestHelpers.CreateClock(), _mapper.Instance);

        var dtos = await handler.Handle(new GetUpcomingConcertsQuery(), CancellationToken.None);

        var dto = Assert.Single(dtos);
        Assert.Equal("Jazz Night", dto.Title);
        Assert.Equal("Draft", dto.Status);
        Assert.Equal(35m, dto.TicketTiers[0].PriceAmount);
        Assert.Equal("EUR", dto.TicketTiers[0].Currency);
    }

    [Fact]
    public async Task GetCustomerTickets_Should_MapTicketsWithSeatDescription()
    {
        var repository = Substitute.For<ITicketRepository>();
        var customerId = Guid.NewGuid();
        var ticket = Ticket.Issue(
            Guid.NewGuid(), Guid.NewGuid(), customerId, Guid.NewGuid(),
            SeatCoordinate.Create("VIP", "A", 7), Money.Create(150m), "qr-payload", TestHelpers.NowUtc);
        repository.GetByCustomerAsync(customerId, Arg.Any<CancellationToken>())
            .Returns(new List<Ticket> { ticket });
        var handler = new GetCustomerTicketsQueryHandler(repository, _mapper.Instance);

        var dtos = await handler.Handle(new GetCustomerTicketsQuery(customerId), CancellationToken.None);

        var dto = Assert.Single(dtos);
        Assert.Equal(ticket.SerialNumber, dto.SerialNumber);
        Assert.Contains("Fila A", dto.SeatDescription);
        Assert.Equal("Issued", dto.Status);
        Assert.Equal(150m, dto.PriceAmount);
    }

    [Fact]
    public async Task GetOrderDetails_WithUnknownOrder_Should_ThrowNotFound()
    {
        var repository = Substitute.For<IOrderRepository>();
        repository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((Order?)null);
        var handler = new GetOrderDetailsQueryHandler(repository, _mapper.Instance);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new GetOrderDetailsQuery(Guid.NewGuid()), CancellationToken.None));
    }

    [Fact]
    public async Task GetOrderDetails_Should_MapOrderWithItems()
    {
        var repository = Substitute.For<IOrderRepository>();
        var items = new List<OrderItem>
        {
            OrderItem.Create(Guid.NewGuid(), Guid.NewGuid(),
                SeatCoordinate.Create("Platea", "C", 4), Money.Create(80m))
        };
        var order = Order.Create(Guid.NewGuid(), Guid.NewGuid(), items, TestHelpers.NowUtc);
        repository.GetByIdAsync(order.Id, Arg.Any<CancellationToken>()).Returns(order);
        var handler = new GetOrderDetailsQueryHandler(repository, _mapper.Instance);

        var dto = await handler.Handle(new GetOrderDetailsQuery(order.Id), CancellationToken.None);

        Assert.Equal(order.Id, dto.Id);
        Assert.Equal(80m, dto.TotalAmount);
        Assert.Single(dto.Items);
        Assert.Contains("Fila C", dto.Items[0].SeatDescription);
    }

    [Fact]
    public async Task GetCustomerProfile_Should_MapCustomer()
    {
        var repository = Substitute.For<ICustomerRepository>();
        var customer = Customer.Register(
            "Luis", "Pérez", Email.Create("luis@example.com"), "555-9999", TestHelpers.NowUtc);
        repository.GetByIdAsync(customer.Id, Arg.Any<CancellationToken>()).Returns(customer);
        var handler = new GetCustomerProfileQueryHandler(repository, _mapper.Instance);

        var dto = await handler.Handle(new GetCustomerProfileQuery(customer.Id), CancellationToken.None);

        Assert.Equal("Luis Pérez", dto.FullName);
        Assert.Equal("luis@example.com", dto.Email);
        Assert.True(dto.IsActive);
    }

    [Fact]
    public async Task GetCustomerProfile_WithUnknownCustomer_Should_ThrowNotFound()
    {
        var repository = Substitute.For<ICustomerRepository>();
        repository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns((Domain.Identity.Entities.Customer?)null);
        var handler = new GetCustomerProfileQueryHandler(repository, _mapper.Instance);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new GetCustomerProfileQuery(Guid.NewGuid()), CancellationToken.None));
    }
}
