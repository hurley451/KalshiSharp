namespace KalshiSharp.Models.WebSocket;

/// <summary>Lifecycle update for an on-request cover market.</summary>
public sealed record CoverMarketLifecycleUpdate : WebSocketMessage<CoverMarketLifecycleUpdate.MessageBody>
{
    /// <inheritdoc />
    public override string Type => "cover_market_lifecycle";

    /// <summary>Cover market lifecycle payload.</summary>
    public sealed record MessageBody
    {
        /// <summary>Market ticker.</summary>
        public required string MarketTicker { get; init; }
        /// <summary>Lifecycle event name, including future values.</summary>
        public required string EventType { get; init; }
        /// <summary>Exchange shard index, present on creation.</summary>
        public int? ExchangeIndex { get; init; }
        /// <summary>Opening time in Unix seconds, present on creation.</summary>
        public long? OpenTs { get; init; }
        /// <summary>Closing time in Unix seconds, present on creation or a close date update.</summary>
        public long? CloseTs { get; init; }
        /// <summary>Determination time in Unix seconds.</summary>
        public long? DeterminationTs { get; init; }
        /// <summary>Settlement time in Unix seconds.</summary>
        public long? SettledTs { get; init; }
        /// <summary>Market result on determination.</summary>
        public string? Result { get; init; }
        /// <summary>Determined settlement value in fixed-point dollars.</summary>
        public string? SettlementValue { get; init; }
        /// <summary>Whether trading is paused on an open market.</summary>
        public bool? IsDeactivated { get; init; }
        /// <summary>Market price level structure on creation.</summary>
        public string? PriceLevelStructure { get; init; }
    }
}
