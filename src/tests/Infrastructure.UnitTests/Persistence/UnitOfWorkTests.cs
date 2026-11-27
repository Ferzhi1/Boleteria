using Application.Common.Events;
using Domain.Catalog.Entities;
using Domain.Catalog.Events;
using Domain.ValueObjects;
using Infrastructure.Persistence;
using MediatR;
using NSubstitute;

namespace Infrastructure.UnitTests.Persistence;

public class UnitOfWorkTests
{
    private static readonly DateTime NowUtc = SqliteTestDatabase.NowUtc;

    [Fact]
    public async Task SaveChangesAsync_WithPendingDomainEvents_PublishesNotificationsAndClearsEvents()
    {
        using var database = new SqliteTestDatabase();
        var concert = Concert.Create(
            "Rock Fest", "The Band", "", NowUtc.AddDays(30), Guid.NewGuid(), NowUtc);
        concert.AddTicketTier("General", Money.Create(50m), 100);
        concert.Publish();

        await using var context = database.CreateContext();
        await context.Concerts.AddAsync(concert);

        var publisher = Substitute.For<IPublisher>();
        var published = new List<INotification>();
        publisher.Publish(Arg.Do<INotification>(n => published.Add(n)), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
        var unitOfWork = new UnitOfWork(context, publisher);

        await unitOfWork.SaveChangesAsync();

        Assert.Equal(2, published.Count);
        var created = Assert.IsType<DomainEventNotification<ConcertCreatedDomainEvent>>(published[0]);
        Assert.Equal(concert.Id, created.DomainEvent.ConcertId);
        var publishedEvent = Assert.IsType<DomainEventNotification<ConcertPublishedDomainEvent>>(published[1]);
        Assert.Equal(concert.Id, publishedEvent.DomainEvent.ConcertId);
        Assert.Empty(concert.DomainEvents);
    }

    [Fact]
    public async Task SaveChangesAsync_WithoutDomainEvents_DoesNotPublishAnything()
    {
        using var database = new SqliteTestDatabase();
        var concert = Concert.Create(
            "Rock Fest", "The Band", "", NowUtc.AddDays(30), Guid.NewGuid(), NowUtc);
        concert.ClearDomainEvents();

        await using var context = database.CreateContext();
        await context.Concerts.AddAsync(concert);

        var publisher = Substitute.For<IPublisher>();
        var unitOfWork = new UnitOfWork(context, publisher);

        await unitOfWork.SaveChangesAsync();

        await publisher.DidNotReceiveWithAnyArgs().Publish(default(INotification)!, default);
    }
}