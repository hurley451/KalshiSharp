namespace KalshiSharp.Models.Enums;

/// <summary>Measurement used by an on-demand weather point market.</summary>
public enum WeatherPointVariable
{
    PrecipHours,
    PrecipTotal,
    MaxTemp,
    MinTemp
}

/// <summary>Comparison used by an on-demand weather point market.</summary>
public enum WeatherPointStrikeType
{
    Greater,
    Less,
    Between
}
