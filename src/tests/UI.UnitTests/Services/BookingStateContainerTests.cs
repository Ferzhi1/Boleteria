using UI.Client.Contracts;
using UI.Client.Services;

namespace UI.UnitTests.Services;

public sealed class BookingStateContainerTests
{
    [Fact]
    public void ToggleSeatSelection_UpToMaxSeats_AllowsEightAndRejectsNinth()
    {
        // Arrange
        var container = new BookingStateContainer();
        var notifications = 0;
        container.OnChange += () => notifications++;
        var seatIds = Enumerable.Range(0, 9).Select(_ => Guid.NewGuid()).ToList();

        // Act
        for (var i = 0; i < BookingStateContainer.MaxSeatsPerHold; i++)
        {
            Assert.True(container.ToggleSeatSelection(seatIds[i]));
        }

        var ninthResult = container.ToggleSeatSelection(seatIds[8]);

        // Assert
        Assert.False(ninthResult);
        Assert.Equal(BookingStateContainer.MaxSeatsPerHold, container.SelectedSeatIds.Count);
        Assert.DoesNotContain(seatIds[8], container.SelectedSeatIds);
        Assert.Equal(8, notifications);
    }

    [Fact]
    public void ToggleSeatSelection_WhenSeatAlreadySelected_RemovesItAndNotifies()
    {
        // Arrange
        var container = new BookingStateContainer();
        var seatId = Guid.NewGuid();
        container.ToggleSeatSelection(seatId);

        var notified = false;
        container.OnChange += () => notified = true;

        // Act
        var result = container.ToggleSeatSelection(seatId);

        // Assert
        Assert.True(result);
        Assert.Empty(container.SelectedSeatIds);
        Assert.True(notified);
    }

    [Fact]
    public void SetActiveConcert_WhenConcertChanges_ClearsSelectionAndNotifies()
    {
        // Arrange
        var container = new BookingStateContainer();
        var concert1 = Guid.NewGuid();
        var concert2 = Guid.NewGuid();
        container.SetActiveConcert(concert1);
        container.ToggleSeatSelection(Guid.NewGuid());

        var notifications = 0;
        container.OnChange += () => notifications++;

        // Act
        container.SetActiveConcert(concert2);
        container.SetActiveConcert(concert2);

        // Assert
        Assert.Equal(concert2, container.ActiveConcertId);
        Assert.Empty(container.SelectedSeatIds);
        Assert.Equal(1, notifications);
    }

    [Fact]
    public void SetActiveHold_WhenOrderBelongsToDifferentHold_ClearsOrderAndUpdatesConcert()
    {
        // Arrange
        var container = new BookingStateContainer();
        var oldHoldId = Guid.NewGuid();
        var newHoldId = Guid.NewGuid();
        var concertId = Guid.NewGuid();

        container.SetCurrentOrder(new OrderDto(
            Guid.NewGuid(),
            Guid.NewGuid(),
            oldHoldId,
            "PendingPayment",
            100m,
            "USD",
            DateTime.UtcNow,
            []));

        var notified = false;
        container.OnChange += () => notified = true;

        var hold = new SeatHoldDto(
            newHoldId,
            concertId,
            Guid.NewGuid(),
            [Guid.NewGuid()],
            DateTime.UtcNow.AddMinutes(10),
            "Active");

        // Act
        container.SetActiveHold(hold);

        // Assert
        Assert.Equal(hold, container.ActiveHold);
        Assert.Equal(concertId, container.ActiveConcertId);
        Assert.Null(container.CurrentOrder);
        Assert.True(notified);
    }

    [Fact]
    public void ClearHold_WhenHoldAndOrderExist_ClearsBothAndNotifiesOnce()
    {
        // Arrange
        var container = new BookingStateContainer();
        var hold = new SeatHoldDto(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            [Guid.NewGuid()],
            DateTime.UtcNow.AddMinutes(10),
            "Active");
        container.SetActiveHold(hold);
        container.SetCurrentOrder(new OrderDto(
            Guid.NewGuid(),
            hold.CustomerId,
            hold.Id,
            "PendingPayment",
            50m,
            "USD",
            DateTime.UtcNow,
            []));

        var notifications = 0;
        container.OnChange += () => notifications++;

        // Act
        container.ClearHold();
        container.ClearHold();

        // Assert
        Assert.Null(container.ActiveHold);
        Assert.Null(container.CurrentOrder);
        Assert.Equal(1, notifications);
    }

    [Fact]
    public void ResetBooking_WhenBookingStatePopulated_ClearsBookingAndPreservesCustomer()
    {
        // Arrange
        var container = new BookingStateContainer();
        var customer = new CustomerDto(Guid.NewGuid(), "Ana", "López", "Ana López", "ana@ejemplo.com", "555", true);
        container.SetCustomer(customer);
        container.ToggleSeatSelection(Guid.NewGuid());
        var hold = new SeatHoldDto(Guid.NewGuid(), Guid.NewGuid(), customer.Id, [Guid.NewGuid()], DateTime.UtcNow.AddMinutes(5), "Active");
        container.SetActiveHold(hold);
        container.SetCurrentOrder(new OrderDto(Guid.NewGuid(), customer.Id, hold.Id, "PendingPayment", 100m, "USD", DateTime.UtcNow, []));

        var notified = false;
        container.OnChange += () => notified = true;

        // Act
        container.ResetBooking();

        // Assert
        Assert.Equal(customer, container.CurrentCustomer);
        Assert.Empty(container.SelectedSeatIds);
        Assert.Null(container.ActiveHold);
        Assert.Null(container.CurrentOrder);
        Assert.True(notified);
    }
}
