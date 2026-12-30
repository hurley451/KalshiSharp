namespace KalshiSharp.Models.Responses;

/// <summary>Event forecast percentile history.</summary>
public sealed record EventForecastHistoryResponse
{
    /// <summary>Forecasts in the requested time range.</summary>
    public required IReadOnlyList<EventForecastHistoryPoint> ForecastHistory { get; init; }
}

/// <summary>Forecast percentiles for one period.</summary>
public sealed record EventForecastHistoryPoint
{
    /// <summary>Event ticker.</summary>
    public required string EventTicker { get; init; }
    /// <summary>Inclusive period end as Unix seconds.</summary>
    public required long EndPeriodTs { get; init; }
    /// <summary>Period length in minutes, or zero for five seconds.</summary>
    public required int PeriodInterval { get; init; }
    /// <summary>Forecasts at requested percentiles.</summary>
    public required IReadOnlyList<EventForecastPercentilePoint> PercentilePoints { get; init; }
}

/// <summary>Forecast value for one percentile.</summary>
public sealed record EventForecastPercentilePoint
{
    /// <summary>Percentile from 0 through 9999.</summary>
    public required int Percentile { get; init; }
    /// <summary>Raw numerical forecast.</summary>
    public required double RawNumericalForecast { get; init; }
    /// <summary>Processed numerical forecast.</summary>
    public required double NumericalForecast { get; init; }
    /// <summary>Human-readable forecast.</summary>
    public required string FormattedForecast { get; init; }
}
