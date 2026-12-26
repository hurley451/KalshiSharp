using KalshiSharp.Models.Enums;

namespace KalshiSharp.Models.WebSocket;

/// <summary>Notification that an RFQ batch was created.</summary>
public sealed record RfqBatchCreatedUpdate : WebSocketMessage<RfqBatchCreatedUpdate.MessageBody>
{
    /// <inheritdoc />
    public override string Type => "rfq_batch_created";

    /// <summary>RFQ batch creation payload.</summary>
    public sealed record MessageBody
    {
        public required string Id { get; init; }
        public required string CreatorId { get; init; }
        public DateTimeOffset CreatedTs { get; init; }
        /// <summary>Legs that may lose; null means the rule is unavailable, not zero.</summary>
        public int? AllowedLegMisses { get; init; }
        public required IReadOnlyList<Leg> Legs { get; init; }
        public required IReadOnlyList<ChildRfq> Rfqs { get; init; }
    }

    /// <summary>A distinct selected leg shared by the batch's child RFQs.</summary>
    public sealed record Leg
    {
        public required string EventTicker { get; init; }
        public required string MarketTicker { get; init; }
        public OrderSide Side { get; init; }
        public string? YesSettlementValueDollars { get; init; }
    }

    /// <summary>A child RFQ and its indices into the batch's legs.</summary>
    public sealed record ChildRfq
    {
        public required string Id { get; init; }
        public required string MarketTicker { get; init; }
        public string? EventTicker { get; init; }
        public string? ContractsFp { get; init; }
        public string? TargetCostDollars { get; init; }
        public string? MveCollectionTicker { get; init; }
        public required IReadOnlyList<int> LegIndices { get; init; }
    }
}

/// <summary>Notification that an RFQ batch closed.</summary>
public sealed record RfqBatchDeletedUpdate : WebSocketMessage<RfqBatchDeletedUpdate.MessageBody>
{
    /// <inheritdoc />
    public override string Type => "rfq_batch_deleted";

    /// <summary>RFQ batch closure payload.</summary>
    public sealed record MessageBody
    {
        public required string Id { get; init; }
        public required string CreatorId { get; init; }
        public required IReadOnlyList<string> RfqIds { get; init; }
        public DateTimeOffset DeletedTs { get; init; }
    }
}
