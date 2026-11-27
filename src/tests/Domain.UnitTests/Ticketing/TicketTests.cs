using Domain.Common;
using Domain.Ticketing.Entities;
using Domain.Ticketing.Enums;
using Domain.Ticketing.Events;
using Domain.ValueObjects;

namespace Domain.UnitTests.Ticketing;

public class TicketTests
{
    private static readonly DateTime NowUtc = new(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);

    private static Ticket IssueTicket() => Ticket.Issue(
        Guid.NewGuid(),
        Guid.NewGuid(),
        Guid.NewGuid(),
        Guid.NewGuid(),
        SeatCoordinate.Create("Platea", "B", 12),
        Money.Create(90m),
        "signed-qr-payload",
        NowUtc);

    [Fact]
    public void Issue_Should_CreateIssuedTicket_WithSerial_And_Event()
    {
        var ticket = IssueTicket();

        Assert.Equal(TicketStatus.Issued, ticket.Status);
        Assert.StartsWith("TKT-20260601-", ticket.SerialNumber);
        Assert.Null(ticket.CheckedInAtUtc);
        Assert.Contains(ticket.DomainEvents, e => e is TicketIssuedDomainEvent);
    }

    [Fact]
    public void Issue_WithEmptyReferenceIds_Should_Throw()
    {
        Assert.Throws<DomainException>(() => Ticket.Issue(
            Guid.Empty, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            SeatCoordinate.Create("VIP", "A", 1), Money.Create(10m), "qr", NowUtc));
    }

    [Fact]
    public void Issue_WithEmptyQrPayload_Should_Throw()
    {
        Assert.Throws<DomainException>(() => Ticket.Issue(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            SeatCoordinate.Create("VIP", "A", 1), Money.Create(10m), "  ", NowUtc));
    }

    [Fact]
    public void CheckIn_Should_SetCheckedIn_And_RaiseEvent()
    {
        var ticket = IssueTicket();
        var checkInTime = NowUtc.AddHours(4);

        ticket.CheckIn(checkInTime);

        Assert.Equal(TicketStatus.CheckedIn, ticket.Status);
        Assert.Equal(checkInTime, ticket.CheckedInAtUtc);
        Assert.Contains(ticket.DomainEvents, e => e is TicketCheckedInDomainEvent);
    }

    [Fact]
    public void CheckIn_Twice_Should_Throw()
    {
        var ticket = IssueTicket();
        ticket.CheckIn(NowUtc);

        Assert.Throws<DomainException>(() => ticket.CheckIn(NowUtc.AddMinutes(1)));
    }

    [Fact]
    public void CheckIn_CancelledTicket_Should_Throw()
    {
        var ticket = IssueTicket();
        ticket.Cancel();

        Assert.Throws<DomainException>(() => ticket.CheckIn(NowUtc));
    }

    [Fact]
    public void Cancel_IssuedTicket_Should_SetCancelled()
    {
        var ticket = IssueTicket();

        ticket.Cancel();

        Assert.Equal(TicketStatus.Cancelled, ticket.Status);
    }

    [Fact]
    public void Cancel_UsedTicket_Should_Throw()
    {
        var ticket = IssueTicket();
        ticket.CheckIn(NowUtc);

        Assert.Throws<DomainException>(() => ticket.Cancel());
    }
}
