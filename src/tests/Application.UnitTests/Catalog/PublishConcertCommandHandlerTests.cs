using Application.Catalog.Commands.PublishConcert;
using Application.Common.Exceptions;
using Application.Interfaces;
using Application.Interfaces.Catalog;
using Domain.Catalog.Entities;
using Domain.Catalog.Enums;
using Domain.Common;
using Domain.ValueObjects;
using NSubstitute;

namespace Application.UnitTests.Catalog;

public class PublishConcertCommandHandlerTests
{
    private readonly IConcertRepository _concertRepository = Substitute.For<IConcertRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly PublishConcertCommandHandler _handler;

    public PublishConcertCommandHandlerTests()
    {
        _handler = new PublishConcertCommandHandler(_concertRepository, _unitOfWork);
    }

    private static Concert CreateDraftConcert(bool withTier = true)
    {
        var concert = Concert.Create(
            "Show", "Artist", "", TestHelpers.NowUtc.AddMonths(1), Guid.NewGuid(), TestHelpers.NowUtc);
        if (withTier)
        {
            concert.AddTicketTier("General", Money.Create(50m), 100);
        }
        return concert;
    }

    [Fact]
    public async Task Handle_WithPublishableConcert_Should_PublishAndSave()
    {
        var concert = CreateDraftConcert();
        _concertRepository.GetByIdAsync(concert.Id, Arg.Any<CancellationToken>()).Returns(concert);

        await _handler.Handle(new PublishConcertCommand(concert.Id), CancellationToken.None);

        Assert.Equal(ConcertStatus.Published, concert.Status);
        _concertRepository.Received(1).Update(concert);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WithUnknownConcert_Should_ThrowNotFound()
    {
        _concertRepository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns((Concert?)null);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            _handler.Handle(new PublishConcertCommand(Guid.NewGuid()), CancellationToken.None));
    }

    [Fact]
    public async Task Handle_WithoutTiers_Should_ThrowDomainException_AndNotSave()
    {
        var concert = CreateDraftConcert(withTier: false);
        _concertRepository.GetByIdAsync(concert.Id, Arg.Any<CancellationToken>()).Returns(concert);

        await Assert.ThrowsAsync<DomainException>(() =>
            _handler.Handle(new PublishConcertCommand(concert.Id), CancellationToken.None));

        await _unitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync(default);
    }
}
