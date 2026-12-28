using System.Globalization;
using KalshiSharp.Models.Common;
using KalshiSharp.Models.Enums;

namespace KalshiSharp.Models.Requests;

/// <summary>Query parameters for listing positions.</summary>
public sealed record PositionQuery : PaginationParameters
{
    /// <summary>Filter by market ticker.</summary>
    public string? Ticker { get; init; }

    /// <summary>Filter by event ticker.</summary>
    public string? EventTicker { get; init; }

    /// <summary>
    /// Restrict results to positions with non-zero values in these fields.
    /// Supported values are <c>position</c> and <c>total_traded</c>.
    /// </summary>
    public IReadOnlyList<string>? CountFilter { get; init; }

    /// <summary>
    /// Optional event-group ordering. Use <c>event_ticker</c> for ascending ticker order.
    /// Keep this value and filters unchanged when following a pagination cursor.
    /// </summary>
    public string? SortBy { get; init; }

    /// <summary>Filter by subaccount, including zero for the primary account.</summary>
    public int? Subaccount { get; init; }

    /// <summary>Filter by exchange index when shard-aware reads are active.</summary>
    public int? ExchangeIndex { get; init; }

    /// <summary>
    /// Filter live positions by settlement state. Omission returns unsettled positions.
    /// Use the historical positions endpoint for archived settled positions.
    /// </summary>
    public PositionSettlementStatus? SettlementStatus { get; init; }

    /// <summary>Builds the query string.</summary>
    public string ToQueryString()
    {
        var builder = new QueryStringBuilder();
        AppendPaginationParameters(builder);
        builder.AppendIfNotEmpty("ticker", Ticker);
        builder.AppendIfNotEmpty("event_ticker", EventTicker);
        builder.AppendIfNotEmpty("sort_by", SortBy);
        if (Subaccount.HasValue)
        {
            builder.Append("subaccount", Subaccount.Value.ToString(CultureInfo.InvariantCulture));
        }
        if (ExchangeIndex.HasValue)
        {
            builder.Append("exchange_index", ExchangeIndex.Value.ToString(CultureInfo.InvariantCulture));
        }
        if (SettlementStatus.HasValue)
        {
            builder.Append("settlement_status", ToWireValue(SettlementStatus.Value));
        }

        if (CountFilter is { Count: > 0 })
        {
            builder.Append("count_filter", string.Join(",", CountFilter));
        }

        return builder.Build();
    }

    private static string ToWireValue(PositionSettlementStatus status) =>
        status switch
        {
            PositionSettlementStatus.Unsettled => "unsettled",
            PositionSettlementStatus.Settled => "settled",
            PositionSettlementStatus.All => "all",
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Unsupported position settlement status.")
        };
}
