using System.Globalization;
using KalshiSharp.Models.Common;

namespace KalshiSharp.Models.Requests;

/// <summary>Query parameters for archived markets.</summary>
public sealed record HistoricalMarketQuery : PaginationParameters
{
    /// <summary>Comma-separated market tickers.</summary>
    public IReadOnlyList<string>? Tickers { get; init; }

    /// <summary>Event ticker filter.</summary>
    public string? EventTicker { get; init; }

    /// <summary>Series ticker filter.</summary>
    public string? SeriesTicker { get; init; }

    /// <summary>Multivariate filter, such as <c>exclude</c>.</summary>
    public string? MveFilter { get; init; }

    /// <summary>Builds the encoded query string.</summary>
    public string ToQueryString()
    {
        var builder = new QueryStringBuilder();
        AppendPaginationParameters(builder);
        if (Tickers is { Count: > 0 })
        {
            builder.Append("tickers", string.Join(',', Tickers));
        }

        builder.AppendIfNotEmpty("event_ticker", EventTicker);
        builder.AppendIfNotEmpty("series_ticker", SeriesTicker);
        builder.AppendIfNotEmpty("mve_filter", MveFilter);
        return builder.Build();
    }
}

/// <summary>Query parameters for archived trades.</summary>
public sealed record HistoricalTradeQuery : PaginationParameters
{
    /// <summary>Market ticker filter.</summary>
    public string? Ticker { get; init; }

    /// <summary>Minimum trade timestamp.</summary>
    public DateTimeOffset? MinTimestamp { get; init; }

    /// <summary>Maximum trade timestamp.</summary>
    public DateTimeOffset? MaxTimestamp { get; init; }

    /// <summary>Optional block-trade filter.</summary>
    public bool? IsBlockTrade { get; init; }

    /// <summary>Builds the encoded query string.</summary>
    public string ToQueryString()
    {
        var builder = new QueryStringBuilder();
        AppendPaginationParameters(builder);
        builder.AppendIfNotEmpty("ticker", Ticker);
        AppendTimestamp(builder, "min_ts", MinTimestamp);
        AppendTimestamp(builder, "max_ts", MaxTimestamp);
        if (IsBlockTrade.HasValue)
        {
            builder.Append("is_block_trade", IsBlockTrade.Value ? "true" : "false");
        }

        return builder.Build();
    }

    private static void AppendTimestamp(QueryStringBuilder builder, string name, DateTimeOffset? value)
    {
        if (value.HasValue)
        {
            builder.Append(name, value.Value.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture));
        }
    }
}

/// <summary>Query parameters for archived fills.</summary>
public sealed record HistoricalFillQuery : PaginationParameters
{
    /// <summary>Market ticker filter.</summary>
    public string? Ticker { get; init; }

    /// <summary>Filter by up to 100 market tickers.</summary>
    public IReadOnlyList<string>? Tickers { get; init; }

    /// <summary>Minimum fill timestamp.</summary>
    public DateTimeOffset? MinTimestamp { get; init; }

    /// <summary>Maximum fill timestamp.</summary>
    public DateTimeOffset? MaxTimestamp { get; init; }

    /// <summary>Optional subaccount filter. Omission returns fills for all permitted subaccounts.</summary>
    public int? Subaccount { get; init; }

    /// <summary>Builds the encoded query string.</summary>
    public string ToQueryString() => BuildTickerTimestampAndSubaccountQuery(
        this,
        Ticker,
        Tickers,
        MinTimestamp,
        MaxTimestamp,
        Subaccount);

    internal static string BuildTickerTimestampAndSubaccountQuery(
        PaginationParameters pagination,
        string? ticker,
        DateTimeOffset? minTimestamp,
        DateTimeOffset? maxTimestamp,
        int? subaccount)
        => BuildTickerTimestampAndSubaccountQuery(
            pagination,
            ticker,
            tickers: null,
            minTimestamp,
            maxTimestamp,
            subaccount);

    private static string BuildTickerTimestampAndSubaccountQuery(
        PaginationParameters pagination,
        string? ticker,
        IReadOnlyList<string>? tickers,
        DateTimeOffset? minTimestamp,
        DateTimeOffset? maxTimestamp,
        int? subaccount)
    {
        if (subaccount is < 0 or > 63)
        {
            throw new ArgumentOutOfRangeException(
                nameof(subaccount),
                subaccount,
                "Subaccount must be between 0 and 63.");
        }

        var builder = new QueryStringBuilder();
        if (pagination.Limit.HasValue)
        {
            builder.Append("limit", pagination.Limit.Value.ToString(CultureInfo.InvariantCulture));
        }

        builder.AppendIfNotEmpty("cursor", pagination.Cursor);
        AppendTickerFilter(builder, ticker, tickers);
        if (minTimestamp.HasValue)
        {
            builder.Append("min_ts", minTimestamp.Value.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture));
        }

        if (maxTimestamp.HasValue)
        {
            builder.Append("max_ts", maxTimestamp.Value.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture));
        }

        if (subaccount.HasValue)
        {
            builder.Append("subaccount", subaccount.Value.ToString(CultureInfo.InvariantCulture));
        }

        return builder.Build();
    }

    private static void AppendTickerFilter(QueryStringBuilder builder, string? ticker, IReadOnlyList<string>? tickers)
    {
        if (!string.IsNullOrEmpty(ticker) && tickers is not null)
        {
            throw new ArgumentException("Specify either Ticker or Tickers, not both.", nameof(tickers));
        }

        if (tickers is not null)
        {
            if (tickers.Count is 0 or > 100)
            {
                throw new ArgumentOutOfRangeException(nameof(tickers), "Between 1 and 100 market tickers must be supplied.");
            }

            if (tickers.Any(string.IsNullOrWhiteSpace))
            {
                throw new ArgumentException("Market tickers cannot contain empty values.", nameof(tickers));
            }

            if (tickers.Distinct(StringComparer.Ordinal).Count() != tickers.Count)
            {
                throw new ArgumentException("Market tickers cannot contain duplicate values.", nameof(tickers));
            }

            builder.Append("ticker", string.Join(',', tickers));
            return;
        }

        builder.AppendIfNotEmpty("ticker", ticker);
    }
}

/// <summary>Query parameters for archived orders.</summary>
public sealed record HistoricalOrderQuery : PaginationParameters
{
    /// <summary>Market ticker filter.</summary>
    public string? Ticker { get; init; }

    /// <summary>Minimum order-update timestamp.</summary>
    public DateTimeOffset? MinTimestamp { get; init; }

    /// <summary>Maximum order-update timestamp.</summary>
    public DateTimeOffset? MaxTimestamp { get; init; }

    /// <summary>Optional subaccount filter. Omission returns orders for all permitted subaccounts.</summary>
    public int? Subaccount { get; init; }

    /// <summary>Builds the encoded query string.</summary>
    public string ToQueryString() => HistoricalFillQuery.BuildTickerTimestampAndSubaccountQuery(
        this,
        Ticker,
        MinTimestamp,
        MaxTimestamp,
        Subaccount);
}

/// <summary>Query parameters for archived positions.</summary>
public sealed record HistoricalPositionQuery : PaginationParameters
{
    /// <summary>Market ticker filter.</summary>
    public string? Ticker { get; init; }

    /// <summary>Event ticker filter.</summary>
    public string? EventTicker { get; init; }

    /// <summary>Optional subaccount filter. Omission returns primary-subaccount positions.</summary>
    public int? Subaccount { get; init; }

    /// <summary>Builds the encoded query string.</summary>
    public string ToQueryString()
    {
        if (Subaccount is < 0 or > 63)
        {
            throw new ArgumentOutOfRangeException(
                nameof(Subaccount),
                Subaccount,
                "Subaccount must be between 0 and 63.");
        }

        var builder = new QueryStringBuilder();
        AppendPaginationParameters(builder);
        builder.AppendIfNotEmpty("ticker", Ticker);
        builder.AppendIfNotEmpty("event_ticker", EventTicker);
        if (Subaccount.HasValue)
        {
            builder.Append("subaccount", Subaccount.Value.ToString(CultureInfo.InvariantCulture));
        }

        return builder.Build();
    }
}
