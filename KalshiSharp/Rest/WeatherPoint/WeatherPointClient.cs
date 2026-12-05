using KalshiSharp.Http;
using KalshiSharp.Models.Enums;
using KalshiSharp.Models.Requests;
using KalshiSharp.Models.Responses;
using System.Globalization;

namespace KalshiSharp.Rest.WeatherPoint;

internal sealed class WeatherPointClient(IKalshiHttpClient httpClient) : IWeatherPointClient
{
    private const string BasePath = "/trade-api/v2/weather_point_markets";
    private readonly IKalshiHttpClient _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));

    public Task<WeatherPointMarketAvailabilityResponse> GetAvailabilityAsync(CancellationToken cancellationToken = default) =>
        _httpClient.SendAsync<WeatherPointMarketAvailabilityResponse>(new KalshiRequest
        {
            Method = HttpMethod.Get,
            Path = $"{BasePath}/availability"
        }, cancellationToken);

    public Task<CreateWeatherPointMarketResponse> CreateAsync(
        CreateWeatherPointMarketRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateRequest(request);

        return _httpClient.SendAsync<CreateWeatherPointMarketResponse>(new KalshiRequest
        {
            Method = HttpMethod.Post,
            Path = BasePath,
            Content = request
        }, cancellationToken);
    }

    private static void ValidateRequest(CreateWeatherPointMarketRequest request)
    {
        if (!Enum.IsDefined(request.Variable)) throw new ArgumentOutOfRangeException(nameof(request));
        if (!Enum.IsDefined(request.StrikeType)) throw new ArgumentOutOfRangeException(nameof(request));
        if (request.Latitude is < -90 or > 90) throw new ArgumentOutOfRangeException(nameof(request));
        if (request.Longitude is < -180 or > 180) throw new ArgumentOutOfRangeException(nameof(request));
        if (request.StartHour is < 0 or > 23) throw new ArgumentOutOfRangeException(nameof(request));
        if (request.EndHour is < 1 or > 24) throw new ArgumentOutOfRangeException(nameof(request));
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Timezone);

        if (!DateOnly.TryParseExact(request.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            throw new ArgumentException("Date must be a YYYY-MM-DD calendar date.", nameof(request));

        if (request.EndDate is not null &&
            (!DateOnly.TryParseExact(request.EndDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var endDate) ||
             (endDate != date && endDate != date.AddDays(1))))
            throw new ArgumentException("EndDate must equal Date or the following calendar day.", nameof(request));

        if (request.EndDate is null || request.EndDate == request.Date)
        {
            if (request.EndHour <= request.StartHour)
                throw new ArgumentException("EndHour must be after StartHour for a same-day window.", nameof(request));
        }
        else if (request.EndHour > request.StartHour)
        {
            throw new ArgumentException("EndHour cannot be after StartHour for an overnight window.", nameof(request));
        }

        switch (request.StrikeType)
        {
            case WeatherPointStrikeType.Greater when request.FloorValue is null || request.CapValue is not null:
                throw new ArgumentException("Greater strikes require FloorValue and omit CapValue.", nameof(request));
            case WeatherPointStrikeType.Less when request.FloorValue is not null || request.CapValue is null:
                throw new ArgumentException("Less strikes require CapValue and omit FloorValue.", nameof(request));
            case WeatherPointStrikeType.Between when request.FloorValue is null || request.CapValue is null || request.FloorValue > request.CapValue:
                throw new ArgumentException("Between strikes require FloorValue and CapValue, with FloorValue not exceeding CapValue.", nameof(request));
        }
    }
}
