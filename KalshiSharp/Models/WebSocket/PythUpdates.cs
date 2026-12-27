using System.Text.Json.Serialization;

namespace KalshiSharp.Models.WebSocket;

/// <summary>A Pyth price or Treasury yield update.</summary>
public sealed record PythValueUpdate : WebSocketMessage<PythValueUpdate.MessageBody>
{
    /// <inheritdoc />
    public override string Type => "pyth_value";

    /// <summary>Price or yield payload.</summary>
    public sealed record MessageBody
    {
        /// <summary>Exact Pyth underlying symbol.</summary>
        public required string UnderlyingTicker { get; init; }
        /// <summary>Quoted value as a fixed-point string. Treasury yields are percentages.</summary>
        public required string ValueUsd { get; init; }
        /// <summary>Source timestamp in Unix milliseconds.</summary>
        public long SourceTsMs { get; init; }
        /// <summary>Kalshi receipt timestamp in Unix milliseconds.</summary>
        public long ReceivedAt { get; init; }
    }
}

/// <summary>Recently streamed Pyth underlying symbols, returned for a list request.</summary>
public sealed record PythUnderlyingList : WebSocketMessage<PythUnderlyingList.MessageBody>
{
    /// <inheritdoc />
    public override string Type => "pyth_value_underlying_list";
    /// <summary>Identifier of the list request.</summary>
    [JsonPropertyName("id")]
    public int Id { get; init; }
    /// <summary>Recently observed symbols, which do not constitute a complete catalog.</summary>
    public sealed record MessageBody
    {
        /// <summary>Observed underlying symbols.</summary>
        public required IReadOnlyList<string> UnderlyingTickers { get; init; }
    }
}
