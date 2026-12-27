using System.Text.Json;
using System.Text.Json.Serialization;
using KalshiSharp.Models.WebSocket;

namespace KalshiSharp.Serialization.Converters;

/// <summary>Dispatches WebSocket envelopes while supporting legacy and current error shapes.</summary>
public sealed class WebSocketMessageConverter : JsonConverter<WebSocketMessage>
{
    /// <inheritdoc />
    public override bool CanConvert(Type typeToConvert) => typeToConvert == typeof(WebSocketMessage);

    /// <inheritdoc />
    public override WebSocketMessage? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var document = JsonDocument.ParseValue(ref reader);
        var root = document.RootElement;
        var type = root.TryGetProperty("type", out var typeElement)
            ? typeElement.GetString()
            : null;

        var targetType = type switch
        {
            "orderbook_delta" => typeof(OrderBookUpdate),
            "orderbook_snapshot" => typeof(OrderBookSnapshot),
            "trade" => typeof(TradeUpdate),
            "heartbeat" => typeof(HeartbeatMessage),
            "order" => typeof(OrderUpdate),
            "user_order" => typeof(UserOrderUpdate),
            "fill" => typeof(FillUpdate),
            "market_position" => typeof(MarketPositionUpdate),
            "subscribed" => typeof(SubscriptionConfirmation),
            "unsubscribed" => typeof(UnsubscriptionConfirmation),
            "error" => ResolveErrorType(root),
            "ok" => typeof(OKMessage),
            "ticker" => typeof(TickerUpdate),
            "pyth_value" => typeof(PythValueUpdate),
            "pyth_value_underlying_list" => typeof(PythUnderlyingList),
            "market_lifecycle_v2" => ResolveMarketLifecycleType(root),
            "multivariate_market_lifecycle" => typeof(MultivariateMarketLifecycleUpdate),
            "cover_market_lifecycle" => typeof(CoverMarketLifecycleUpdate),
            "event_lifecycle" => typeof(EventLifecycleUpdate),
            "milestone_updated" => typeof(MilestoneUpdated),
            "event_finalized" => typeof(EventFinalizedNotification),
            "event_fee_update" => typeof(EventFeeUpdate),
            "order_group_update" => typeof(OrderGroupUpdate),
            "rfq_created" => typeof(RfqCreatedUpdate),
            "rfq_deleted" => typeof(RfqDeletedUpdate),
            "rfq_batch_created" => typeof(RfqBatchCreatedUpdate),
            "rfq_batch_deleted" => typeof(RfqBatchDeletedUpdate),
            "batch_quote_created" => typeof(BatchQuoteCreatedUpdate),
            "rfq_batch_best_quotes" => typeof(RfqBatchBestQuotesUpdate),
            "batch_quote_accepted" => typeof(BatchQuoteAcceptedUpdate),
            "rfq_batch_executed" => typeof(RfqBatchExecutedUpdate),
            "batch_quote_executed" => typeof(BatchQuoteExecutedUpdate),
            "quote_created" => typeof(QuoteCreatedUpdate),
            "quote_accepted" => typeof(QuoteAcceptedUpdate),
            "quote_executed" => typeof(QuoteExecutedUpdate),
            _ => null
        };

        if (targetType is null)
        {
            return UnknownMessage.Create(type ?? "unknown", root.Clone());
        }

        return (WebSocketMessage?)JsonSerializer.Deserialize(root.GetRawText(), targetType, options);
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, WebSocketMessage value, JsonSerializerOptions options) =>
        JsonSerializer.Serialize(writer, value, value.GetType(), options);

    private static Type ResolveErrorType(JsonElement root) =>
        root.TryGetProperty("msg", out var message) && message.ValueKind == JsonValueKind.Object
            ? typeof(ErrorMessageV2)
            : typeof(ErrorMessage);

    private static Type ResolveMarketLifecycleType(JsonElement root) =>
        root.TryGetProperty("msg", out var message) &&
        message.ValueKind == JsonValueKind.Object &&
        message.TryGetProperty("event_type", out var eventType) &&
        eventType.GetString() == "event_finalized"
            ? typeof(EventFinalizedUpdate)
            : typeof(MarketLifecycleUpdate);
}
