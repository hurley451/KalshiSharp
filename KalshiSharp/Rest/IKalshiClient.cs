using KalshiSharp.Rest.CfBenchmarks;
using KalshiSharp.Rest.Events;
using KalshiSharp.Rest.Exchange;
using KalshiSharp.Rest.Historical;
using KalshiSharp.Rest.Incentives;
using KalshiSharp.Rest.LiveData;
using KalshiSharp.Rest.Markets;
using KalshiSharp.Rest.Orders;
using KalshiSharp.Rest.OrderGroups;
using KalshiSharp.Rest.Portfolio;
using KalshiSharp.Rest.Series;
using KalshiSharp.Rest.StructuredTargets;
using KalshiSharp.Rest.Milestones;
using KalshiSharp.Rest.Users;
using KalshiSharp.Rest.Account;
using KalshiSharp.Rest.ApiKeys;
using KalshiSharp.Rest.Communications;
using KalshiSharp.Rest.Multivariate;
using KalshiSharp.Rest.WeatherPoint;

namespace KalshiSharp.Rest;

/// <summary>
/// Root client interface for the Kalshi API, providing access to all sub-clients.
/// </summary>
public interface IKalshiClient : IDisposable
{
    /// <summary>Gets the authenticated CF Benchmarks REST passthrough when supported.</summary>
    ICfBenchmarksClient? CfBenchmarks => null;

    /// <summary>Gets account usage and rate-limit discovery when supported.</summary>
    IAccountClient? Account => null;

    /// <summary>Gets API-key administration endpoints when supported.</summary>
    IApiKeyClient? ApiKeys => null;

    /// <summary>Gets communications and RFQ-related endpoints when supported.</summary>
    ICommunicationsClient? Communications => null;

    /// <summary>Gets multivariate event collection endpoints when supported.</summary>
    IMultivariateClient? Multivariate => null;

    /// <summary>Gets explicit on-demand weather point market operations when supported.</summary>
    IWeatherPointClient? WeatherPointMarkets => null;

    /// <summary>
    /// Gets the exchange client for status and schedule endpoints.
    /// </summary>
    IExchangeClient Exchange { get; }

    /// <summary>
    /// Gets the markets client for market data endpoints.
    /// </summary>
    IMarketClient Markets { get; }

    /// <summary>
    /// Gets the events client for event endpoints.
    /// </summary>
    IEventClient Events { get; }

    /// <summary>
    /// Gets the orders client for order management endpoints.
    /// </summary>
    IOrderClient Orders { get; }

    /// <summary>
    /// Gets the active V2 event-order mutation client when the implementation supports it.
    /// </summary>
    IOrderClientV2? OrdersV2 => null;

    /// <summary>
    /// Gets the order-group client when the implementation supports it.
    /// </summary>
    IOrderGroupClient? OrderGroups => null;

    /// <summary>
    /// Gets the explicit historical-data client when the implementation supports it.
    /// </summary>
    IHistoricalClient? Historical => null;

    /// <summary>
    /// Gets the incentive-program client when the implementation supports it.
    /// </summary>
    IIncentiveClient? Incentives => null;

    /// <summary>
    /// Gets the live-data client when the implementation supports it.
    /// </summary>
    ILiveDataClient? LiveData => null;

    /// <summary>
    /// Gets the portfolio client for balance, positions, and fills endpoints.
    /// </summary>
    IPortfolioClient Portfolio { get; }

    /// <summary>
    /// Gets the users client for user profile endpoints.
    /// </summary>
    IUserClient Users { get; }

    /// <summary>
    /// Gets the series discovery client when the implementation supports it.
    /// </summary>
    ISeriesClient? Series => null;

    /// <summary>
    /// Gets the structured-target client when the implementation supports it.
    /// </summary>
    IStructuredTargetClient? StructuredTargets => null;

    /// <summary>
    /// Gets the milestone client when the implementation supports it.
    /// </summary>
    IMilestoneClient? Milestones => null;
}
