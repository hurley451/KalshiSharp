namespace KalshiSharp.Models.Responses;

/// <summary>Public Designated Liquidity Provider program listing.</summary>
public sealed record DlpProgramsResponse
{
    /// <summary>Gets programs whose DLP application round is currently open.</summary>
    public required IReadOnlyList<DlpBiddingPeriodResponse> BiddingPeriods { get; init; }

    /// <summary>Gets programs with selected DLPs whose incentive period has not ended.</summary>
    public required IReadOnlyList<DlpIncentivizedSeriesResponse> IncentivizedSeries { get; init; }
}

/// <summary>A DLP program currently accepting bids.</summary>
public sealed record DlpBiddingPeriodResponse
{
    /// <summary>Gets the unique DLP program identifier.</summary>
    public required string Id { get; init; }

    /// <summary>Gets the program category.</summary>
    public required string Category { get; init; }

    /// <summary>Gets the program title.</summary>
    public required string Title { get; init; }

    /// <summary>Gets the series covered by the program.</summary>
    public required IReadOnlyList<string> SeriesTickers { get; init; }

    /// <summary>Gets when the incentive period starts.</summary>
    public required DateTimeOffset PeriodStart { get; init; }

    /// <summary>Gets when the incentive period ends.</summary>
    public required DateTimeOffset PeriodEnd { get; init; }

    /// <summary>Gets the number of DLPs the program seeks.</summary>
    public required int TargetDlps { get; init; }

    /// <summary>Gets when bidding closes.</summary>
    public required DateTimeOffset ClosesTs { get; init; }
}

/// <summary>A DLP program with selected DLPs.</summary>
public sealed record DlpIncentivizedSeriesResponse
{
    /// <summary>Gets the unique DLP program identifier.</summary>
    public required string Id { get; init; }

    /// <summary>Gets the program category.</summary>
    public required string Category { get; init; }

    /// <summary>Gets the program title.</summary>
    public required string Title { get; init; }

    /// <summary>Gets the series covered by the program.</summary>
    public required IReadOnlyList<string> SeriesTickers { get; init; }

    /// <summary>Gets when the incentive period starts.</summary>
    public required DateTimeOffset PeriodStart { get; init; }

    /// <summary>Gets when the incentive period ends.</summary>
    public required DateTimeOffset PeriodEnd { get; init; }

    /// <summary>Gets the number of DLPs selected for the program.</summary>
    public required int SelectedDlps { get; init; }
}
