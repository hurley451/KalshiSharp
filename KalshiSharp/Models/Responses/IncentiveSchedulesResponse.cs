namespace KalshiSharp.Models.Responses;

/// <summary>Response containing the current recurring incentive schedules.</summary>
public sealed record IncentiveSchedulesResponse
{
    /// <summary>Gets the schedules that have not ended.</summary>
    public required IReadOnlyList<IncentiveScheduleResponse> Schedules { get; init; }
}

/// <summary>Recurring incentive terms for a series or event.</summary>
public sealed record IncentiveScheduleResponse
{
    /// <summary>Gets the covered series ticker, when the schedule is series-scoped.</summary>
    public string? SeriesTicker { get; init; }

    /// <summary>Gets the covered series title, when supplied.</summary>
    public string? SeriesTitle { get; init; }

    /// <summary>Gets the covered series category, when supplied.</summary>
    public string? SeriesCategory { get; init; }

    /// <summary>Gets the covered event ticker, when the schedule is event-scoped.</summary>
    public string? EventTicker { get; init; }

    /// <summary>Gets the covered event title, when supplied.</summary>
    public string? EventTitle { get; init; }

    /// <summary>Gets the incentive type without restricting future values.</summary>
    public required string IncentiveType { get; init; }

    /// <summary>Gets the schedule source.</summary>
    public required string Source { get; init; }

    /// <summary>Gets the reward amount in the API's documented units.</summary>
    public required long Reward { get; init; }

    /// <summary>Gets the earning-window length in days.</summary>
    public required int WindowDays { get; init; }

    /// <summary>Gets the schedule description.</summary>
    public required string Description { get; init; }

    /// <summary>Gets whether the terms apply to every market in scope.</summary>
    public required bool AllMarkets { get; init; }

    /// <summary>Gets when the schedule was posted.</summary>
    public required DateTimeOffset PostedTs { get; init; }

    /// <summary>Gets when the schedule was last updated.</summary>
    public required DateTimeOffset UpdatedTs { get; init; }

    /// <summary>Gets the optional discount factor in basis points.</summary>
    public int? DiscountFactorBps { get; init; }

    /// <summary>Gets the optional fixed-point target size.</summary>
    public string? TargetSizeFp { get; init; }

    /// <summary>Gets when the schedule ends.</summary>
    public required DateTimeOffset Ends { get; init; }
}
