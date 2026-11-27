using UI.Client.Contracts;

namespace UI.Client.Services;

public interface IConcertTicketingApiClient
{
    Task<IReadOnlyList<ConcertDto>> GetUpcomingConcertsAsync(
        string? artist = null,
        string? search = null,
        CancellationToken ct = default);

    Task<ConcertDto> GetConcertByIdAsync(Guid concertId, CancellationToken ct = default);

    Task<IReadOnlyList<SeatDto>> GetConcertSeatsAsync(Guid concertId, CancellationToken ct = default);

    Task<SeatHoldDto> HoldSeatsAsync(
        Guid concertId,
        Guid customerId,
        IReadOnlyList<Guid> seatIds,
        CancellationToken ct = default);

    Task<OrderDto> CreateOrderFromHoldAsync(Guid seatHoldId, CancellationToken ct = default);

    Task<OrderDto> PayOrderAsync(Guid orderId, string paymentMethodToken, CancellationToken ct = default);

    Task<OrderDto> GetOrderDetailsAsync(Guid orderId, CancellationToken ct = default);

    Task<Guid> RegisterCustomerAsync(RegisterCustomerModel model, CancellationToken ct = default);

    Task<CustomerDto> GetCustomerProfileAsync(Guid customerId, CancellationToken ct = default);

    Task<IReadOnlyList<TicketDto>> GetCustomerTicketsAsync(Guid customerId, CancellationToken ct = default);
}
