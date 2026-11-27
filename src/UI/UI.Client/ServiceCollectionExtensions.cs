using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using UI.Client.Contracts;
using UI.Client.Services;
using UI.Client.Validation;

namespace UI.Client;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddConcertTicketingClientServices(
        this IServiceCollection services,
        string apiBaseUrl)
    {
        var normalizedBaseUrl = string.IsNullOrWhiteSpace(apiBaseUrl)
            ? "http://localhost:5264/"
            : $"{apiBaseUrl.TrimEnd('/')}/";

        services.AddSingleton(new ApiClientOptions(normalizedBaseUrl.TrimEnd('/')));
        services.AddScoped<BookingStateContainer>();
        services.AddScoped(_ => new HttpClient { BaseAddress = new Uri(normalizedBaseUrl) });
        services.AddScoped<IConcertTicketingApiClient, ConcertTicketingApiClient>();
        services.AddScoped<ISeatHubClient, SeatHubClient>();

        services.AddScoped<IValidator<RegisterCustomerModel>, RegisterCustomerModelValidator>();
        services.AddScoped<IValidator<PaymentFormModel>, PaymentFormModelValidator>();
        services.AddScoped<IValidator<HoldSeatsRequestModel>, HoldSeatsRequestValidator>();

        return services;
    }
}
