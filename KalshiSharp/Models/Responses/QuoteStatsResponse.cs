using System.Text.Json.Serialization;

namespace KalshiSharp.Models.Responses;

/// <summary>Quote confirmation statistics for the latest accepted quotes.</summary>
public sealed record QuoteStatsResponse
{
    /// <summary>Statistics for single RFQs.</summary>
    [JsonPropertyName("single")]
    public required QuoteStatsCounts SingleRfqs { get; init; }

    /// <summary>Statistics for RFQ batches.</summary>
    public required QuoteStatsCounts Batch { get; init; }

    /// <summary>Start of the latest burst, or null if there has been none.</summary>
    public DateTimeOffset? LastBurstStartedTs { get; init; }
}

/// <summary>Counts of accepted, confirmed, and penalized quotes.</summary>
public sealed record QuoteStatsCounts
{
    /// <summary>Number of accepted quotes.</summary>
    public int AcceptedCount { get; init; }
    /// <summary>Number of confirmed quotes.</summary>
    public int ConfirmedCount { get; init; }
    /// <summary>Number of penalized quotes.</summary>
    public int PenalizedCount { get; init; }
}
