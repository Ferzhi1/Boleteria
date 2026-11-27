using Application.Catalog.Commands.CreateConcert;
using Application.Common.Exceptions;
using Application.Interfaces;
using Application.Interfaces.Catalog;
using Domain.Catalog.Entities;
using Domain.ValueObjects;
using NSubstitute;

namespace Application.UnitTests.Catalog;

public class CreateConcertCommandHandlerTests
{
    private readonly IConcertRepository _concertRepository = Substitute.For<IConcertRepository>();
    private readonly IVenueRepository _venueRepository = Substitute.For<IVenueRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly CreateConcertCommandHandler _handler;

    public CreateConcertCommandHandlerTests()
    {
        _handler = new CreateConcertCommandHandler(
            _concertRepository, _venueRepository, _unitOfWork, TestHelpers.CreateClock());
    }

    private static CreateConcertCommand ValidCommand(Guid venueId) => new(
        "Rock Fest",
        "The Band",
        "Gran concierto",
        TestHelpers.NowUtc.AddMonths(2),
        venueId,
        [new CreateConcertTierRequest("General", 50m, "USD", 100)]);

    private void SetupExistingVenue(Guid venueId)
    {
        var venue = Venue.Create("Auditorio", VenueAddress.Create("Calle 1", "Ciudad", "País", "00000"));
        _venueRepository.GetByIdAsync(venueId, Arg.Any<CancellationToken>()).Returns(venue);
    }

    [Fact]
    public async Task Handle_WithValidCommand_Should_PersistConcertWithTiers()
    {
        var venueId = Guid.NewGuid();
        SetupExistingVenue(venueId);
        Concert? saved = null;
        await _concertRepository.AddAsync(
            Arg.Do<Concert>(c => saved = c), Arg.Any<CancellationToken>());

        var concertId = await _handler.Handle(ValidCommand(venueId), CancellationToken.None);

        Assert.NotEqual(Guid.Empty, concertId);
        Assert.NotNull(saved);
        Assert.Equal("Rock Fest", saved!.Title);
        Assert.Single(saved.TicketTiers);
        Assert.Equal(100, saved.TicketTiers.First().AllocatedCapacity);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WithUnknownVenue_Should_ThrowNotFound()
    {
        _venueRepository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns((Venue?)null);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            _handler.Handle(ValidCommand(Guid.NewGuid()), CancellationToken.None));

        await _concertRepository.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
        await _unitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync(default);
    }

    [Fact]
    public async Task Handle_Should_CreateMultipleTiers()
    {
        var venueId = Guid.NewGuid();
        SetupExistingVenue(venueId);
        var command = ValidCommand(venueId) with
        {
            Tiers =
            [
                new CreateConcertTierRequest("VIP", 150m, "USD", 20),
                new CreateConcertTierRequest("General", 50m, "USD", 200)
            ]
        };
        Concert? saved = null;
        await _concertRepository.AddAsync(Arg.Do<Concert>(c => saved = c), Arg.Any<CancellationToken>());

        await _handler.Handle(command, CancellationToken.None);

        Assert.Equal(2, saved!.TicketTiers.Count);
    }
}
