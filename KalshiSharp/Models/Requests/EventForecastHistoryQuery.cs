using System.Globalization;
using KalshiSharp.Models.Common;

namespace KalshiSharp.Models.Requests;

/// <summary>Parameters for event forecast percentile history.</summary>
public sealed record EventForecastHistoryQuery
{
    /// <summary>One to ten percentile values, each from 0 through 9999.</summary>
    public required IReadOnlyList<int> Percentiles { get; init; }
    /// <summary>Inclusive start of the requested range; fractional seconds are truncated.</summary>
    public required DateTimeOffset StartTimestamp { get; init; }
    /// <summary>Inclusive end of the requested range; fractional seconds are truncated.</summary>
    public required DateTimeOffset EndTimestamp { get; init; }
    /// <summary>Interval in minutes: 0 for five seconds, or 1, 60, or 1440.</summary>
    public required int PeriodInterval { get; init; }

    /// <summary>Builds the query string for the request.</summary>
    public string ToQueryString()
    {
        ArgumentNullException.ThrowIfNull(Percentiles);
        if (Percentiles.Count is < 1 or > 10 || Percentiles.Any(p => p is < 0 or > 9999))
            throw new ArgumentException("Specify one to ten percentiles from 0 through 9999.", nameof(Percentiles));
        if (PeriodInterval is not (0 or 1 or 60 or 1440))
            throw new ArgumentOutOfRangeException(nameof(PeriodInterval));
        var start = StartTimestamp.ToUnixTimeSeconds();
        var end = EndTimestamp.ToUnixTimeSeconds();
        var alignment = PeriodInterval == 0 ? 5 : 60;
        var period = PeriodInterval == 0 ? 5L : PeriodInterval * 60L;
        if (end < start || start % alignment != 0 || end % alignment != 0 || end - start > 5000L * period)
            throw new ArgumentException("Timestamps must be aligned, ordered, and span at most 5000 periods.");
        var builder = new QueryStringBuilder();
        foreach (var percentile in Percentiles)
            builder.Append("percentiles", percentile.ToString(CultureInfo.InvariantCulture));
        builder.Append("start_ts", start.ToString(CultureInfo.InvariantCulture));
        builder.Append("end_ts", end.ToString(CultureInfo.InvariantCulture));
        builder.Append("period_interval", PeriodInterval.ToString(CultureInfo.InvariantCulture));
        return builder.Build();
    }
}
