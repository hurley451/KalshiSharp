using KalshiSharp.Models.Enums;

namespace KalshiSharp.Models.Responses;

/// <summary>Availability of on-demand weather point markets.</summary>
public sealed record WeatherPointMarketAvailabilityResponse
{
    public required bool Enabled { get; init; }
    public required IReadOnlyList<WeatherPointDomain> Domains { get; init; }
    public required IReadOnlyList<WeatherPointVariableAvailability> Variables { get; init; }
    public required int MaxWindowDays { get; init; }
    public required int MaxWindowHours { get; init; }
}

public sealed record WeatherPointDomain
{
    public required string Name { get; init; }
    public required double North { get; init; }
    public required double South { get; init; }
    public required double West { get; init; }
    public required double East { get; init; }
}

public sealed record WeatherPointVariableAvailability
{
    public required WeatherPointVariable Variable { get; init; }
    public required IReadOnlyList<string> Domains { get; init; }
}

/// <summary>Result of an explicit on-demand weather point market request.</summary>
public sealed record CreateWeatherPointMarketResponse
{
    public required string EventTicker { get; init; }
    public required string MarketTicker { get; init; }
    public required bool Created { get; init; }
    public required double Latitude { get; init; }
    public required double Longitude { get; init; }
}
