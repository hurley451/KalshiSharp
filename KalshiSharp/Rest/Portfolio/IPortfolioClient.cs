using KalshiSharp.Models.Requests;
using KalshiSharp.Models.Responses;

namespace KalshiSharp.Rest.Portfolio;

/// <summary>
/// Client for portfolio operations including balance, positions, and fills.
/// </summary>
public interface IPortfolioClient
{
    /// <summary>
    /// Retrieves the user's account balance.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The account balance details.</returns>
    Task<BalanceResponse> GetBalanceAsync(CancellationToken cancellationToken = default);

    /// <summary>Retrieves an explicitly scoped balance.</summary>
    Task<BalanceResponse> GetBalanceAsync(BalanceQuery query, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("This portfolio client does not support scoped balances.");

    /// <summary>Gets balances for all accessible subaccounts.</summary>
    Task<SubaccountBalancesResponse> GetSubaccountBalancesAsync(CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("This portfolio client does not support all-subaccount balances.");

    /// <summary>Creates a new numbered subaccount.</summary>
    Task<CreateSubaccountResponse> CreateSubaccountAsync(
        CreateSubaccountRequest? request = null,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("This portfolio client does not support subaccount creation.");

    /// <summary>Transfers funds between two subaccounts.</summary>
    Task TransferBetweenSubaccountsAsync(
        CreateSubaccountTransferRequest request,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("This portfolio client does not support subaccount transfers.");

    /// <summary>Transfers funds between exchange instances or shards within the account.</summary>
    Task<IntraAccountTransferResponse> IntraAccountTransferAsync(
        IntraAccountTransferRequest request,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("This portfolio client does not support intra-account transfers.");

    /// <summary>Lists intra-account transfers, newest first.</summary>
    Task<IntraAccountTransfersResponse> ListIntraAccountTransfersAsync(
        IntraAccountTransferQuery? query = null,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("This portfolio client does not support intra-account transfer history.");

    /// <summary>Gets an intra-account transfer by its ID.</summary>
    Task<SingleIntraAccountTransferResponse> GetIntraAccountTransferAsync(
        string transferId,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("This portfolio client does not support intra-account transfer reads.");

    /// <summary>Lists subaccount transfer history.</summary>
    Task<SubaccountTransfersResponse> ListSubaccountTransfersAsync(
        SubaccountTransferQuery? query = null,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("This portfolio client does not support subaccount transfer history.");

    /// <summary>Gets netting settings for all subaccounts.</summary>
    Task<SubaccountNettingResponse> GetSubaccountNettingAsync(CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("This portfolio client does not support subaccount netting.");

    /// <summary>Updates whether netting is enabled for one subaccount.</summary>
    Task UpdateSubaccountNettingAsync(
        UpdateSubaccountNettingRequest request,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("This portfolio client does not support subaccount netting.");

    /// <summary>Gets the total value of resting orders and exchange-index breakdowns.</summary>
    Task<TotalRestingOrderValueResponse> GetTotalRestingOrderValueAsync(CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("This portfolio client does not support resting order value summaries.");

    /// <summary>Retrieves target balance allocations across exchange indexes.</summary>
    Task<TargetBalanceAllocationResponse> GetTargetBalanceAllocationAsync(CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("This portfolio client does not support target balance allocations.");

    /// <summary>
    /// Replaces target balance allocations across exchange indexes. An empty allocation list disables automatic
    /// rebalancing.
    /// </summary>
    Task SetTargetBalanceAllocationAsync(
        SetTargetBalanceAllocationRequest request,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("This portfolio client does not support target balance allocations.");

    /// <summary>
    /// Lists positions with optional filtering and pagination.
    /// </summary>
    /// <param name="cursor">Cursor for pagination.</param>
    /// <param name="limit">Maximum number of positions to return.</param>
    /// <param name="ticker">Optional market ticker filter.</param>
    /// <param name="eventTicker">Optional event ticker filter.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A paged list of positions.</returns>
    Task<PositionsResponse> ListPositionsAsync(
        string? cursor = null,
        int? limit = null,
        string? ticker = null,
        string? eventTicker = null,
        CancellationToken cancellationToken = default);

    /// <summary>Lists positions using the current query contract.</summary>
    Task<PositionsResponse> ListPositionsAsync(PositionQuery query, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("This portfolio client does not support the current position query contract.");

    /// <summary>
    /// Lists fills (trade executions) with optional filtering and pagination.
    /// </summary>
    /// <param name="cursor">Cursor for pagination.</param>
    /// <param name="limit">Maximum number of fills to return.</param>
    /// <param name="ticker">Optional market ticker filter.</param>
    /// <param name="orderId">Optional order ID filter.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A paged list of fills.</returns>
    Task<FillsResponse> ListFillsAsync(
        string? cursor = null,
        int? limit = null,
        string? ticker = null,
        string? orderId = null,
        CancellationToken cancellationToken = default);

    /// <summary>Lists fills using the current query contract.</summary>
    Task<FillsResponse> ListFillsAsync(FillQuery query, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("This portfolio client does not support the current fill query contract.");

    /// <summary>Lists settlement history using the current query contract.</summary>
    Task<SettlementsResponse> ListSettlementsAsync(
        SettlementQuery? query = null,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("This portfolio client does not support settlement history.");

    /// <summary>Lists credit history using the current query contract.</summary>
    Task<CreditHistoryResponse> ListCreditHistoryAsync(
        CreditHistoryQuery? query = null,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("This portfolio client does not support credit history.");
}
