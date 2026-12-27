namespace KalshiSharp.WebSockets.Subscriptions;

/// <summary>Subscription for all on-request cover market and event lifecycle updates.</summary>
public sealed record CoverMarketLifecycleSubscription : WebSocketSubscription
{
    /// <summary>Cover lifecycle channel identifier.</summary>
    public const string ChannelName = "cover_market_lifecycle";

    /// <inheritdoc />
    public override string Channel => ChannelName;

    /// <inheritdoc />
    internal override SubscriptionParams CreateSubscribeParams() => new() { Channels = [ChannelName] };
}
