using KalshiSharp.Models.Requests;
using KalshiSharp.Models.Responses;

namespace KalshiSharp.Rest.WeatherPoint;

/// <summary>Client for explicit on-demand weather point market operations.</summary>
public interface IWeatherPointClient
{
    /// <summary>Gets weather-point market availability without creating a market.</summary>
    Task<WeatherPointMarketAvailabilityResponse> GetAvailabilityAsync(CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("This client does not support weather point market availability.");

    /// <summary>Explicitly creates or retrieves a weather point market for the supplied request.</summary>
    Task<CreateWeatherPointMarketResponse> CreateAsync(
        CreateWeatherPointMarketRequest request,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("This client does not support weather point market creation.");
}
