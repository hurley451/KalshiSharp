using KalshiSharp.Models.Enums;

namespace KalshiSharp.Models.Requests;

/// <summary>Request to explicitly create or retrieve an on-demand weather point market.</summary>
public sealed record CreateWeatherPointMarketRequest
{
    public required double Latitude { get; init; }
    public required double Longitude { get; init; }
    public required WeatherPointVariable Variable { get; init; }
    public required WeatherPointStrikeType StrikeType { get; init; }
    public int? FloorValue { get; init; }
    public int? CapValue { get; init; }
    public required string Date { get; init; }
    public string? EndDate { get; init; }
    public required int StartHour { get; init; }
    public required int EndHour { get; init; }
    public required string Timezone { get; init; }
}
