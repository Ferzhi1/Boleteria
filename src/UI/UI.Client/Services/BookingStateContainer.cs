using UI.Client.Contracts;

namespace UI.Client.Services;

/// <summary>
/// Contenedor de estado Scoped por circuito/sesión para coordinar cliente activo,
/// selección de asientos, bloqueo temporal (hold) y orden en curso.
/// </summary>
public sealed class BookingStateContainer
{
    public const int MaxSeatsPerHold = 8;

    private readonly List<Guid> _selectedSeatIds = [];

    public CustomerDto? CurrentCustomer { get; private set; }
    public Guid? ActiveConcertId { get; private set; }
    public IReadOnlyList<Guid> SelectedSeatIds => _selectedSeatIds.AsReadOnly();
    public SeatHoldDto? ActiveHold { get; private set; }
    public OrderDto? CurrentOrder { get; private set; }

    public event Action? OnChange;

    public void SetCustomer(CustomerDto? customer)
    {
        CurrentCustomer = customer;
        NotifyStateChanged();
    }

    public void SetActiveConcert(Guid concertId)
    {
        if (ActiveConcertId == concertId)
        {
            return;
        }

        ActiveConcertId = concertId;
        _selectedSeatIds.Clear();
        NotifyStateChanged();
    }

    public bool ToggleSeatSelection(Guid seatId)
    {
        var existingIndex = _selectedSeatIds.IndexOf(seatId);
        if (existingIndex >= 0)
        {
            _selectedSeatIds.RemoveAt(existingIndex);
            NotifyStateChanged();
            return true;
        }

        if (_selectedSeatIds.Count >= MaxSeatsPerHold)
        {
            return false;
        }

        _selectedSeatIds.Add(seatId);
        NotifyStateChanged();
        return true;
    }

    public void RemoveSeatsFromSelection(IEnumerable<Guid> seatIds)
    {
        var idSet = seatIds.ToHashSet();
        var removed = _selectedSeatIds.RemoveAll(id => idSet.Contains(id));
        if (removed > 0)
        {
            NotifyStateChanged();
        }
    }

    public void ClearSelection()
    {
        if (_selectedSeatIds.Count == 0)
        {
            return;
        }

        _selectedSeatIds.Clear();
        NotifyStateChanged();
    }

    public void SetActiveHold(SeatHoldDto? hold)
    {
        ActiveHold = hold;
        if (hold is not null)
        {
            ActiveConcertId = hold.ConcertId;
            if (CurrentOrder is not null && CurrentOrder.SeatHoldId != hold.Id)
            {
                CurrentOrder = null;
            }
        }

        NotifyStateChanged();
    }

    public void ClearHold()
    {
        if (ActiveHold is null && CurrentOrder is null)
        {
            return;
        }

        ActiveHold = null;
        CurrentOrder = null;
        NotifyStateChanged();
    }

    public void SetCurrentOrder(OrderDto? order)
    {
        CurrentOrder = order;
        NotifyStateChanged();
    }

    public void ResetBooking()
    {
        _selectedSeatIds.Clear();
        ActiveHold = null;
        CurrentOrder = null;
        NotifyStateChanged();
    }

    private void NotifyStateChanged() => OnChange?.Invoke();
}
