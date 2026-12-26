using KalshiSharp.Models.Enums;

namespace KalshiSharp.Models.WebSocket;

/// <summary>A quote for one child RFQ in a batch notification.</summary>
public sealed record BatchChildQuote
{
    public required string QuoteId { get; init; }
    public required string RfqId { get; init; }
    public required string MarketTicker { get; init; }
    public string? EventTicker { get; init; }
    public string? YesBidDollars { get; init; }
    public string? NoBidDollars { get; init; }
    public string? YesContractsOfferedFp { get; init; }
    public string? NoContractsOfferedFp { get; init; }
    public string? RfqTargetCostDollars { get; init; }
    public string? ContractsAcceptedFp { get; init; }
}

/// <summary>Notification that a batch quote was created.</summary>
public sealed record BatchQuoteCreatedUpdate : WebSocketMessage<BatchQuoteCreatedUpdate.MessageBody>
{
    public override string Type => "batch_quote_created";
    public sealed record MessageBody
    {
        public required string BatchQuoteId { get; init; }
        public required string RfqBatchId { get; init; }
        public required string QuoteCreatorId { get; init; }
        public DateTimeOffset? CreatedTs { get; init; }
        public required IReadOnlyList<BatchChildQuote> Quotes { get; init; }
        public int? Subaccount { get; init; }
    }
}

/// <summary>Current best quotes for each RFQ in a batch.</summary>
public sealed record RfqBatchBestQuotesUpdate : WebSocketMessage<RfqBatchBestQuotesUpdate.MessageBody>
{
    public override string Type => "rfq_batch_best_quotes";
    public sealed record MessageBody
    {
        public required string RfqBatchId { get; init; }
        public string? ClientBatchId { get; init; }
        /// <summary>Apply a snapshot only when its version exceeds the last applied version.</summary>
        public long Version { get; init; }
        public DateTimeOffset? UpdatedTs { get; init; }
        public bool YesComplete { get; init; }
        public bool NoComplete { get; init; }
        public required IReadOnlyList<BestQuote> Rfqs { get; init; }
        public int? Subaccount { get; init; }
    }
    public sealed record BestQuote
    {
        public required string RfqId { get; init; }
        public required string MarketTicker { get; init; }
        public string? EventTicker { get; init; }
        public string? YesBidDollars { get; init; }
        public string? NoBidDollars { get; init; }
        public string? ContractsFp { get; init; }
        public string? YesContractsOfferedFp { get; init; }
        public string? NoContractsOfferedFp { get; init; }
        public string? RfqTargetCostDollars { get; init; }
    }
}

/// <summary>Notification that a batch quote was accepted.</summary>
public sealed record BatchQuoteAcceptedUpdate : WebSocketMessage<BatchQuoteAcceptedUpdate.MessageBody>
{
    public override string Type => "batch_quote_accepted";
    public sealed record MessageBody
    {
        public required string BatchQuoteId { get; init; }
        public required string RfqBatchId { get; init; }
        public required string QuoteCreatorId { get; init; }
        public required string RfqCreatorId { get; init; }
        public OrderSide? AcceptedSide { get; init; }
        public DateTimeOffset? AcceptedTs { get; init; }
        public required IReadOnlyList<BatchChildQuote> Quotes { get; init; }
        public int? Subaccount { get; init; }
    }
}

/// <summary>Execution outcome for an RFQ batch.</summary>
public sealed record RfqBatchExecutedUpdate : WebSocketMessage<RfqBatchExecutedUpdate.MessageBody>
{
    public override string Type => "rfq_batch_executed";
    public sealed record MessageBody : BatchExecutionBody
    {
        public string? ClientBatchId { get; init; }
        public int? Subaccount { get; init; }
    }
}

/// <summary>Execution outcome for a batch quote.</summary>
public sealed record BatchQuoteExecutedUpdate : WebSocketMessage<BatchQuoteExecutedUpdate.MessageBody>
{
    public override string Type => "batch_quote_executed";
    public sealed record MessageBody : BatchExecutionBody
    {
        public required string BatchQuoteId { get; init; }
        public int? Subaccount { get; init; }
    }
}

/// <summary>Shared batch execution results; child failures can accompany successes.</summary>
public abstract record BatchExecutionBody
{
    public required string RfqBatchId { get; init; }
    public required string RfqCreatorId { get; init; }
    public required IReadOnlyList<string> ExecutedRfqIds { get; init; }
    public required IReadOnlyList<string> FailedRfqIds { get; init; }
    public DateTimeOffset? ExecutedTs { get; init; }
    public string? CloseReason { get; init; }
}
