namespace KalshiSharp.WebSockets.Subscriptions;

/// <summary>Authenticated subscription to the paid Pyth underlying value feed.</summary>
public sealed record PythSubscription : WebSocketSubscription
{
    /// <summary>Channel identifier.</summary>
    public const string ChannelName = "pyth_value";

    /// <inheritdoc />
    public override string Channel => ChannelName;

    /// <summary>Exact Pyth symbols, or ["all"]. Null starts an empty subscription.</summary>
    public IReadOnlyList<string>? UnderlyingTickers { get; init; }

    /// <inheritdoc />
    internal override SubscriptionParams CreateSubscribeParams()
    {
        if (UnderlyingTickers?.Any(string.IsNullOrWhiteSpace) == true)
            throw new ArgumentException("Underlying tickers cannot be blank.", nameof(UnderlyingTickers));
        return new SubscriptionParams { Channels = [ChannelName], UnderlyingTickers = UnderlyingTickers };
    }
}

/// <summary>Action on a Pyth subscription's underlying ticker selection.</summary>
public enum PythSubscriptionUpdateAction
{
    /// <summary>Add selected tickers or enable all-mode with ["all"].</summary>
    SubscribeUnderlyings,
    /// <summary>Remove selected tickers or disable all-mode with ["all"].</summary>
    UnsubscribeUnderlyings,
    /// <summary>Request the recently streamed underlying ticker list.</summary>
    UnderlyingList
}
