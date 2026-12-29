namespace KalshiSharp.Models.Responses;

/// <summary>A page of intra-account transfers, newest first.</summary>
public sealed record IntraAccountTransfersResponse
{
    /// <summary>Transfer records.</summary>
    public required IReadOnlyList<IntraAccountTransfer> Transfers { get; init; }

    /// <summary>Cursor for the next page, omitted at the end.</summary>
    public string? Cursor { get; init; }
}

/// <summary>Response containing one intra-account transfer.</summary>
public sealed record SingleIntraAccountTransferResponse
{
    /// <summary>The requested transfer.</summary>
    public required IntraAccountTransfer Transfer { get; init; }
}

/// <summary>An intra-account transfer record.</summary>
public sealed record IntraAccountTransfer
{
    /// <summary>Transfer identifier.</summary>
    public required string TransferId { get; init; }

    /// <summary>Client identifier, when provided at creation.</summary>
    public string? ClientTransferId { get; init; }

    /// <summary>Source exchange instance.</summary>
    public required string Source { get; init; }

    /// <summary>Destination exchange instance.</summary>
    public required string Destination { get; init; }

    /// <summary>Source exchange shard index.</summary>
    public required int SourceExchangeShard { get; init; }

    /// <summary>Destination exchange shard index.</summary>
    public required int DestinationExchangeShard { get; init; }

    /// <summary>Transfer amount as a fixed-point dollar string.</summary>
    public required string Amount { get; init; }

    /// <summary>Transfer status, including pending, complete or failed. Unknown values are preserved.</summary>
    public required string Status { get; init; }

    /// <summary>Creation time as a Unix timestamp in seconds.</summary>
    public required long CreatedTs { get; init; }
}
