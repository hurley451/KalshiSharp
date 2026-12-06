using KalshiSharp.Models.Requests;
using KalshiSharp.Models.Responses;

namespace KalshiSharp.Rest.Incentives;

/// <summary>
/// Client for Kalshi incentive-program endpoints.
/// </summary>
public interface IIncentiveClient
{
    /// <summary>Lists incentive programs with optional filtering and pagination.</summary>
    /// <param name="query">Optional filters and pagination parameters.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A page of incentive programs.</returns>
    Task<IncentiveProgramsResponse> ListIncentiveProgramsAsync(
        IncentiveProgramQuery? query = null,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the public recurring incentive schedules that have not ended.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The current incentive schedules.</returns>
    Task<IncentiveSchedulesResponse> GetIncentiveSchedulesAsync(
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("This incentive client does not support incentive schedule reads.");

    /// <summary>Gets the public Designated Liquidity Provider program listing.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Programs currently taking bids and programs with selected DLPs.</returns>
    Task<DlpProgramsResponse> GetDlpProgramsAsync(
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("This incentive client does not support DLP program reads.");
}
