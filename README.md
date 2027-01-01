# KalshiSharp

[![NuGet](https://img.shields.io/nuget/v/KalshiSharp.svg)](https://www.nuget.org/packages/KalshiSharp)
[![NuGet downloads](https://img.shields.io/nuget/dt/KalshiSharp.svg)](https://www.nuget.org/packages/KalshiSharp)
[![CI](https://github.com/Hurley451/KalshiSharp/actions/workflows/main.yml/badge.svg)](https://github.com/Hurley451/KalshiSharp/actions/workflows/main.yml)
[![License](https://img.shields.io/github/license/Hurley451/KalshiSharp.svg)](LICENSE)
[![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4.svg)](https://dotnet.microsoft.com/download/dotnet/8.0)
[![GitHub stars](https://img.shields.io/github/stars/Hurley451/KalshiSharp.svg?style=social)](https://github.com/Hurley451/KalshiSharp/stargazers)

A production-grade .NET 8 SDK for the [Kalshi](https://kalshi.com) prediction market API.

KalshiSharp gives C# and .NET applications typed access to Kalshi REST endpoints, WebSocket
streams, RSA-PSS authentication, rate limiting, dependency injection, and current fixed-point
market contracts without hand-rolling HTTP signing or JSON models.

KalshiSharp is the first reference target for
[KalshiCore](https://github.com/hurley451/KalshiCore), the shared contract and
conformance framework for the Kalshi SDK family. See
[KalshiCore conformance](docs/KALSHICORE.md) for local validation details.

## Features

- **Core API Coverage**: REST clients for exchange, markets, events, orders, portfolio, users, and historical data
- **Real-time WebSocket**: Order book, ticker, trade, fill, position, and user-order subscriptions with auto-reconnect
- **Async-First**: All operations are async/await with proper cancellation support
- **Thread-Safe**: Safe for concurrent use from multiple threads
- **Strongly Typed**: Complete type coverage with nullable reference types enabled
- **Automatic Signing**: RSA-PSS request signing handled transparently
- **Resilience**: Built-in retry with exponential backoff, rate limiting, and circuit breaker
- **Observability**: OpenTelemetry tracing and metrics integration
- **Dependency Injection**: First-class support for `IServiceCollection`

## Why KalshiSharp?

- **Built for Kalshi's current API contracts**: fixed-point prices, shard-aware routing, V2 orders, historical data, and fast-moving market metadata.
- **Production-oriented defaults**: RSA-PSS signing, retry, rate limiting, cancellation support, typed exceptions, and DI-friendly client construction.
- **Real-time ready**: WebSocket subscriptions for order books, ticker, trades, fills, positions, user orders, lifecycle, and market updates.
- **Package-first workflow**: published on NuGet with CI, coverage, vulnerability audit, pack, and package-smoke verification.

## API Coverage

| Area | Coverage |
|------|----------|
| Exchange and account metadata | Status, schedule, rate-limit discovery |
| Markets and events | Listing, details, order books, candlesticks, dynamic price grids, localized text |
| Orders | Legacy order reads plus current V2 create, amend, decrease, cancel, batch, and order groups |
| Portfolio | Balance, positions, fills, settlements, subaccounts, transfers, resting value, target allocation |
| Historical data | Cutoff, markets, candlesticks, trades, fills, orders, positions |
| Reference data | Series, structured targets, milestones, multivariate collections, live weather data |
| Communications and admin | Communications identity, RFQs, quotes, and API-key administration |
| WebSocket | Public market streams, private account streams, reconnect, replay, and typed messages |

See [API coverage](docs/API_COVERAGE.md) for a fuller map and [visibility tracking](docs/VISIBILITY.md) for repository discovery metrics.

## Installation

```bash
dotnet add package KalshiSharp
```

## Quick Start

### Basic Usage

```csharp
using KalshiSharp.Configuration;
using KalshiSharp.Rest;

// Create a client with your API credentials
using var client = new KalshiClient(new KalshiClientOptions
{
    ApiKey = "your-api-key",
    ApiSecret = "-----BEGIN PRIVATE KEY-----\n...\n-----END PRIVATE KEY-----", // RSA private key in PEM format
    Environment = KalshiEnvironment.Demo // or Production
});

var status = await client.Exchange.GetStatusAsync();
Console.WriteLine($"Trading Active: {status.TradingActive}");
```

### With Dependency Injection (ASP.NET Core)

For applications using dependency injection:

```csharp
using KalshiSharp.Configuration;
using KalshiSharp.DependencyInjection;

// In Program.cs or Startup.cs
services.AddKalshiClient(options =>
{
    options.ApiKey = configuration["Kalshi:ApiKey"]!;
    options.ApiSecret = configuration["Kalshi:ApiSecret"]!;
    options.Environment = KalshiEnvironment.Production;
});

// Inject IKalshiClient directly
public class MyService(IKalshiClient client)
{
    public async Task DoSomethingAsync()
    {
        var markets = await client.Markets.ListMarketsAsync();
    }
}
```

### Localized Market Responses

Kalshi can return localized market text and rules when a preferred language is configured.
Use one BCP 47 language tag. Spanish and Portuguese, including regional variants such as
`es-MX` and `pt-BR`, are currently documented. Valid but unsupported tags, or an omitted
value, fall back to English.

```csharp
using var client = new KalshiClient(new KalshiClientOptions
{
    ApiKey = "your-api-key",
    ApiSecret = "-----BEGIN PRIVATE KEY-----\n...\n-----END PRIVATE KEY-----",
    Environment = KalshiEnvironment.Production,
    PreferredLanguage = "es-MX"
});
```

### Get Exchange Schedule

```csharp
var schedule = await client.Exchange.GetScheduleAsync();
Console.WriteLine($"Standard hours entries: {schedule.Schedule.StandardHours.Count}");
Console.WriteLine($"Maintenance windows: {schedule.Schedule.MaintenanceWindows.Count}");
```

### List Markets with Pagination

```csharp
using KalshiSharp.Models.Enums;
using KalshiSharp.Models.Requests;

var query = new MarketQuery
{
    Limit = 10,
    Status = MarketStatus.Active
};

var page1 = await client.Markets.ListMarketsAsync(query);

foreach (var market in page1.Items)
{
    Console.WriteLine($"{market.Ticker}: {market.Title}");
    Console.WriteLine($"  Yes: ${market.YesBidDollars} / ${market.YesAskDollars}");
}

// Fetch next page
if (page1.HasMore)
{
    var page2 = await client.Markets.ListMarketsAsync(query with { Cursor = page1.Cursor });
}
```

### Get Order Book

```csharp
var orderBook = await client.Markets.GetOrderBookAsync("TICKER-ABC");

Console.WriteLine($"Yes levels: {orderBook.OrderbookFp.YesDollars.Count}");
Console.WriteLine($"No levels: {orderBook.OrderbookFp.NoDollars.Count}");

// Each level is [fixed-point dollar price, fixed-point quantity]
foreach (var level in orderBook.OrderbookFp.YesDollars)
{
    Console.WriteLine($"  ${level[0]}: {level[1]} contracts");
}
```

### Read Event Metadata and Page Its Markets

Use a metadata-only event read when the event can contain many markets, then page those markets through the existing market query.

```csharp
var eventMetadata = await client.Events.GetEventMetadataAsync("EVENT-TICKER");

var marketPage = await client.Markets.ListMarketsAsync(new MarketQuery
{
    EventTicker = eventMetadata.EventTicker,
    Limit = 100
});
```

### Discover Series

Series access is an optional client capability for discovering recurring contracts.

```csharp
using KalshiSharp.Models.Requests;

var seriesClient = client.Series
    ?? throw new NotSupportedException("This client does not provide series discovery.");

var series = await seriesClient.ListSeriesAsync(new SeriesQuery
{
    Category = "Climate and Weather",
    Tags = ["Daily temperature"],
    IncludeVolume = true
});

foreach (var item in series.Items)
{
    var discoveryCategories = item.Categories is { Count: > 0 }
        ? string.Join(", ", item.Categories)
        : item.Category;
    Console.WriteLine($"{item.Ticker}: {item.Title} ({discoveryCategories})");
}
```

### Read Fee Changes and Market Waiver Metadata

```csharp
var seriesChanges = await client.Exchange.GetSeriesFeeChangesAsync(new SeriesFeeChangesQuery
{
    SeriesTicker = "KXEXAMPLE",
    ShowHistorical = true
});
var eventPage = await client.Events.GetEventFeeChangesAsync(new EventFeeChangesQuery
{
    EventTicker = "KXEXAMPLE-EVENT",
    Limit = 100
});
// Pass eventPage.Cursor unchanged on the next request; stop when it is empty.
var market = await client.Markets.GetMarketAsync("KXEXAMPLE-EVENT-MARKET");
DateTimeOffset? waiverExpires = market.FeeWaiverExpirationTime;
```

These are public, bodyless SDK GETs: `/series/fee_changes` (not paginated) and
`/events/fee_changes` (limit 1..1000, default 100). Null `ShowHistorical` omits the
filter; explicit false is sent. Scheduled changes retain IDs, tickers, timestamps,
wire fee-type strings (including future values), and decimal multipliers without
binary floating-point conversion. Multiplier numbers must be mathematically
representable by `decimal`: excess precision, underflow and overflow fail
deserialization rather than rounding; exact exponent and zero forms are accepted.
Event override fields are required but nullable:
null clears that override to the parent series value; zero is not null. Missing
required fields or null collections fail deserialization rather than implying no
changes. Empty event pages retain their cursor; cursor emptiness, not row count,
determines completion. Alternate client implementations default these new methods
to `NotSupportedException`.

`MarketResponse.FeeWaiverExpirationTime` retains the supplied offset with
`DateTimeOffset` tick precision; omitted or null remains null. It is metadata, not proof of fee-free
execution. This SDK slice does not choose an effective fee schedule, calculate
maker/taker or account-specific fees, or implement per-order rounding accumulators.
Read failures use the existing SDK exceptions; these methods add no retries.

Contract sources: [series fee changes](https://docs.kalshi.com/api-reference/exchange/get-series-fee-changes),
[event fee changes](https://docs.kalshi.com/api-reference/events/get-event-fee-changes),
[market waiver metadata](https://docs.kalshi.com/api-reference/market/get-market), and
[fee rounding](https://docs.kalshi.com/getting_started/fee_rounding).

### Discover Structured Targets and Milestones

Structured targets identify participants, teams, or other subjects, while milestones connect
those targets to scheduled events and live data.

```csharp
using KalshiSharp.Models.Requests;

var targets = client.StructuredTargets
    ?? throw new NotSupportedException("This client does not provide structured-target access.");
var milestones = client.Milestones
    ?? throw new NotSupportedException("This client does not provide milestone access.");

var playerTargets = await targets.ListStructuredTargetsAsync(new StructuredTargetQuery
{
    Type = "basketball_player",
    Competition = "NBA",
    PageSize = 100
});

foreach (var target in playerTargets.Items)
{
    Console.WriteLine($"{target.Name}: {target.Details?.ImageUrl}");
}

var upcoming = await milestones.ListMilestonesAsync(new MilestoneQuery
{
    Limit = 100,
    MinimumStartDate = DateTimeOffset.UtcNow,
    Competition = "Pro Basketball (M)"
});

foreach (var milestone in upcoming.Items)
{
    Console.WriteLine($"{milestone.Title}: {milestone.StartDate:u}");
}
```

### Multivariate Event Collections

Multivariate collections describe combo-market creation rules. Use the collection price grid
for newly created markets, then use each market's own `PriceRanges` after creation.

```csharp
using KalshiSharp.Models.Requests;

var multivariate = client.Multivariate
    ?? throw new NotSupportedException("This client does not provide multivariate collection access.");

var collections = await multivariate.ListEventCollectionsAsync(new MultivariateEventCollectionQuery
{
    Status = "open",
    SeriesTicker = "KXEXAMPLE",
    Limit = 100
});

foreach (var collection in collections.Items)
{
    Console.WriteLine($"{collection.CollectionTicker}: {collection.PriceLevelStructure}");
    Console.WriteLine($"  Allowed leg misses: {collection.AllowedLegMisses?.ToString() ?? \"unavailable\"}");
    foreach (var range in collection.PriceRanges)
    {
        Console.WriteLine($"  ${range.Start} - ${range.End}: step ${range.Step}");
    }
}
```

### Weather Live Data

Weather live-data access is an optional client capability for city temperature indexes and
their published calibration timeline.

```csharp
using KalshiSharp.Models.Requests;

var liveData = client.LiveData
    ?? throw new NotSupportedException("This client does not provide live-data access.");

var weather = await liveData.GetWeatherIndexAsync("miami", new WeatherIndexQuery
{
    LastSec = 3600,
    Detailed = true
});

foreach (var point in weather.Timeseries)
{
    Console.WriteLine($"{point.T}: {point.V?.ToString() ?? "incomplete"}");
}

var calibrations = await liveData.GetWeatherIndexCalibrationsAsync("miami");
Console.WriteLine($"Calibration records: {calibrations.Calibrations.Count}");

var milestoneData = await liveData.GetLiveDataAsync("milestone-id", new LiveDataQuery
{
    IncludePlayerStats = true
});
Console.WriteLine($"{milestoneData.LiveData.Type}: {milestoneData.LiveData.MilestoneId}");

var eventData = await liveData.GetEventLiveDataAsync("EVENT-TICKER");
Console.WriteLine($"{eventData.LiveData.Type}: {eventData.LiveData.DefaultRange}");
```

### Place and Cancel Orders

Kalshi documents the legacy `/portfolio/orders` write endpoints as removed, returning HTTP 410
with code `deprecated_v1_order_endpoint`. Migrate `client.Orders.CreateOrderAsync`,
`AmendOrderAsync`, and `CancelOrderAsync` to the corresponding methods on `client.OrdersV2`.
V2 uses different request and response models, including a single-book bid/ask side and fixed-point
dollar prices, so review the [V2 contract](https://docs.kalshi.com/api-reference/orders/create-order-v2)
when migrating. Order reads remain available through `client.Orders`.

A post-only order that crosses on entry returns `400 invalid_order` with `post only cross`
details. Such an order is omitted from order lists, and its order and queue-position reads return
404. Cancellation notifications remain available on `user_orders`, with
`LastUpdateReason` set to `PostOnlyCrossCancel`.

```csharp
using KalshiSharp.Models.Requests;

// Create an order through the current V2 event-order API
var request = new CreateOrderRequestV2
{
    Ticker = "TICKER-ABC",
    Side = OrderBookSide.Bid,
    Count = "10.00",
    Price = "0.4500",
    TimeInForce = EventOrderTimeInForce.GoodTillCanceled,
    SelfTradePreventionType = SelfTradePreventionType.TakerAtCross,
    ClientOrderId = Guid.NewGuid().ToString("N"),
    ExchangeIndex = -1 // auto-route by ticker
};

var ordersV2 = client.OrdersV2
    ?? throw new NotSupportedException("This client does not provide the V2 order capability.");

var order = await ordersV2.CreateOrderAsync(request);
Console.WriteLine($"Order ID: {order.OrderId}, remaining: {order.RemainingCount}");

// Preserve queue priority while changing only the expiration. This assumes the
// order's price and total count have not been amended since creation.
var amended = await ordersV2.AmendOrderAsync(order.OrderId, new AmendOrderRequestV2
{
    Ticker = request.Ticker,
    Side = request.Side,
    Price = request.Price,
    Count = request.Count,
    ExpirationTime = DateTimeOffset.UtcNow.AddDays(1).ToUnixTimeSeconds(),
    ExchangeIndex = request.ExchangeIndex
});

// Cancel the order
var cancelled = await ordersV2.CancelOrderAsync(order.OrderId, new CancelOrderQueryV2
{
    ExchangeIndex = -1,
    MarketTicker = request.Ticker
});

// Emergency cancellation of a Direct member's resting event-market orders across shards.
// Without a filter, an unrestricted key can cancel orders in any subaccount; a restricted
// key is limited to its locked subaccount. Orders placed during the request may also be
// cancelled. Success does not guarantee that no orders remain; list resting orders to
// verify. Cancel by ID for routine work.
await ordersV2.CancelAllOrdersAsync();

// Restrict the same operation to one subaccount.
await ordersV2.CancelAllOrdersAsync(subaccount: 2);
```

### Order Groups

```csharp
var orderGroups = client.OrderGroups
    ?? throw new NotSupportedException("This client does not provide order-group access.");

var group = await orderGroups.CreateOrderGroupAsync(new CreateOrderGroupRequest
{
    ExchangeIndex = 1,
    Subaccount = 0,
    ContractsLimitFp = "25.00"
});

await orderGroups.TriggerOrderGroupAsync(group.OrderGroupId!, new TriggerOrderGroupRequest
{
    ExchangeIndex = 1,
    Subaccount = 0
});

// Count each fill in one market as five contracts toward every group limit.
await orderGroups.UpdateOrderGroupMultiplierAsync(new UpdateOrderGroupMultiplierRequest
{
    MarketTicker = "TICKER-ABC",
    Multiplier = 5,
    Subaccount = 0
});
```

### Portfolio Information

```csharp
// Get balance
var balance = await client.Portfolio.GetBalanceAsync();
Console.WriteLine($"Balance: ${balance.BalanceDollars}");

// List positions
var positions = await client.Portfolio.ListPositionsAsync(new PositionQuery
{
    SettlementStatus = PositionSettlementStatus.Unsettled
});
foreach (var position in positions.Items)
{
    Console.WriteLine($"{position.Ticker}: {position.PositionFp} contracts");
}

// List fills
var fills = await client.Portfolio.ListFillsAsync();

// Filter fills to one or more market tickers.
var selectedFills = await client.Portfolio.ListFillsAsync(new FillQuery
{
    Tickers = ["MARKET-A", "MARKET-B"]
});

// List settlements across all subaccounts, or scope to one subaccount.
var settlements = await client.Portfolio.ListSettlementsAsync(new SettlementQuery
{
    Subaccount = 0,
    Limit = 100
});

// Transfer funds between subaccounts on a specific exchange shard.
await client.Portfolio.TransferBetweenSubaccountsAsync(new CreateSubaccountTransferRequest
{
    ClientTransferId = Guid.NewGuid(),
    FromSubaccount = 0,
    ToSubaccount = 2,
    AmountCents = 5_000,
    ExchangeIndex = 0
});

var transferHistory = await client.Portfolio.ListSubaccountTransfersAsync(new SubaccountTransferQuery
{
    Limit = 100
});

// Transfer funds between exchange instances or shards. Amount is in centicents.
var intraAccountTransfer = await client.Portfolio.IntraAccountTransferAsync(new IntraAccountTransferRequest
{
    ClientTransferId = Guid.NewGuid(), // primary-account retries only
    Source = ExchangeInstance.EventContract,
    Destination = ExchangeInstance.Margined,
    Amount = 1_000_000,
    SourceExchangeShard = 0,
    DestinationExchangeShard = 1
});
Console.WriteLine($"Transfer ID: {intraAccountTransfer.TransferId}");

// Read transfer status or page through transfer history.
var transfer = await client.Portfolio.GetIntraAccountTransferAsync(intraAccountTransfer.TransferId);
var transfers = await client.Portfolio.ListIntraAccountTransfersAsync(new IntraAccountTransferQuery
{
    Limit = 100
});
Console.WriteLine($"Status: {transfer.Transfer.Status}; next cursor: {transfers.Cursor}");

// FCM-only resting order summary
var resting = await client.Portfolio.GetTotalRestingOrderValueAsync();
Console.WriteLine($"Resting order value: {resting.TotalRestingOrderValue} cents");
```

### Historical Data

Historical access is explicit. Existing live methods are never rerouted automatically.

```csharp
var historical = client.Historical
    ?? throw new NotSupportedException("This client does not provide historical data access.");

var cutoff = await historical.GetCutoffAsync();
Console.WriteLine($"Markets before {cutoff.MarketSettledTs:u} are historical");

var archived = await historical.ListMarketsAsync(new HistoricalMarketQuery
{
    SeriesTicker = "KXHIGHNY",
    Limit = 100
});
```

### Incentive Programs

```csharp
using KalshiSharp.Models.Enums;
using KalshiSharp.Models.Requests;

var incentives = client.Incentives
    ?? throw new NotSupportedException("This client does not provide incentive-program access.");

var programs = await incentives.ListIncentiveProgramsAsync(new IncentiveProgramQuery
{
    Status = IncentiveProgramStatus.Active,
    Type = IncentiveProgramType.Liquidity,
    Limit = 100
});

foreach (var program in programs.Items)
{
    Console.WriteLine($"{program.MarketTicker}: {program.TargetSizeFp} contracts");
}
```

Liquidity programs starting on or after January 1, 2027 at 12:00 AM Eastern are scored and paid for each 24 hours from `StartDate`. `PeriodReward` remains the total period pool, split into equal daily pools; daily payouts depend on scores and excluded snapshots, with a $0.01 minimum payment per user per day. `PaidOut` becomes true after the program ends, every day has been scored, and all payments due have been submitted. Earlier programs are scored and paid once for the whole period.

The shared endpoint also supports `IncentiveProgramType.MarginMakerVolume` and `IncentiveProgramType.MarginTakerVolume`. Margin programs may omit `MarketId`, `MarketTicker`, and other event-only fields; `MaxRewardPerAccount` exposes the optional account reward cap in centi-cents.

### Target Balance Allocation

```csharp
using KalshiSharp.Models.Enums;
using KalshiSharp.Models.Requests;

var currentAllocation = await client.Portfolio.GetTargetBalanceAllocationAsync();

await client.Portfolio.SetTargetBalanceAllocationAsync(new SetTargetBalanceAllocationRequest
{
    Allocations =
    [
        new TargetBalanceAllocationRequest { ExchangeIndex = 0, Percent = 70 },
        new TargetBalanceAllocationRequest { ExchangeIndex = 2, Percent = 30 }
    ],
    RestingMarginReservation = RestingMarginReservation.None
});
```

Percentages must total 100 unless the allocation list is empty, which disables automatic rebalancing. Omit `RestingMarginReservation` to keep Kalshi's default `sum` policy.

### API Key Administration

Kalshi can create or generate RSA and Ed25519 keys. The built-in signer supports RSA only. A compatible custom signer can be supplied to the dependency-injection REST pipeline; the convenience REST client and built-in WebSocket client do not support Ed25519. Omit `KeyType` when generating a key to use Kalshi's RSA default.

```csharp
using KalshiSharp.Models.Common;
using KalshiSharp.Models.Requests;

var apiKeys = client.ApiKeys
    ?? throw new NotSupportedException("This client does not provide API-key administration.");

var keys = await apiKeys.ListApiKeysAsync();
foreach (var key in keys.ApiKeys)
{
    Console.WriteLine($"{key.ApiKeyId}: {key.Name} ({key.KeyType ?? "unknown algorithm"})");
}

var generated = await apiKeys.GenerateApiKeyAsync(new GenerateApiKeyRequest
{
    Name = "readonly-reporting",
    Scopes = [ApiKeyScopes.Read]
});

// Store generated.PrivateKey immediately. Kalshi returns it once and the SDK redacts it from ToString().
Console.WriteLine($"Generated API key: {generated.ApiKeyId}");
```

### Communications

A post-only quote that would cross is rejected when created. A confirmed post-only quote
can also be rejected at execution if there is crossing liquidity.

```csharp
using KalshiSharp.Models.Requests;

var communications = client.Communications
    ?? throw new NotSupportedException("This client does not provide communications access.");

var identity = await communications.GetCommunicationsIdAsync();
Console.WriteLine($"Communications ID: {identity.CommunicationsId}");

// Quote statistics have a separate limit of one request per second. Coordinate
// requests across client instances that share an account.
var quoteStats = await communications.GetQuoteStatsAsync();
Console.WriteLine($"Confirmed single-RFQ quotes: {quoteStats.SingleRfqs.ConfirmedCount}");

var rfqs = await communications.ListRfqsAsync(new RfqQuery
{
    MarketTicker = "MARKET-ABC",
    UserFilter = CommunicationsUserFilter.Self
});

var createdRfq = await communications.CreateRfqAsync(new CreateRfqRequest
{
    MarketTicker = "MARKET-ABC",
    ContractsFp = "10.00",
    TargetCostDollars = "5.6000",
    RestRemainder = true
});

var quote = await communications.CreateQuoteAsync(new CreateQuoteRequest
{
    RfqId = createdRfq.Id,
    YesBid = "0.5600",
    NoBid = "0.4400",
    RestRemainder = false,
    PostOnly = true
});

var scopedQuote = await communications.GetQuoteAsync(createdRfq.Id, quote.Id);
await communications.AcceptQuoteAsync(
    createdRfq.Id,
    scopedQuote.Quote.Id,
    new AcceptQuoteRequest { AcceptedSide = "yes" });
await communications.ConfirmQuoteAsync(createdRfq.Id, scopedQuote.Quote.Id);

var blockTrade = await communications.ProposeBlockTradeAsync(new ProposeBlockTradeRequest
{
    BuyerUserId = "buyer-user-id",
    SellerUserId = "seller-user-id",
    MarketTicker = "MARKET-ABC",
    PriceCentiCents = 5600,
    Centicount = 10000,
    MakerSide = "yes",
    ExpirationTs = DateTimeOffset.UtcNow.AddMinutes(5),
    BuyerSubaccount = 0
});

await communications.AcceptBlockTradeProposalAsync(
    blockTrade.BlockTradeProposalId,
    new AcceptBlockTradeProposalRequest { Subaccount = 0 });
```

### WebSocket Real-Time Updates

```csharp
using KalshiSharp.Configuration;
using KalshiSharp.WebSockets;
using KalshiSharp.WebSockets.Subscriptions;
using KalshiSharp.Models.WebSocket;

// Create WebSocket client
await using var wsClient = new KalshiWebSocketClient(new KalshiClientOptions
{
    ApiKey = "your-api-key",
    ApiSecret = "-----BEGIN PRIVATE KEY-----\n...\n-----END PRIVATE KEY-----",
    Environment = KalshiEnvironment.Production
});

// Connect and subscribe
await wsClient.ConnectAsync();
await wsClient.SubscribeAsync(OrderBookSubscription.ForMarkets("TICKER-ABC") with
{
    UseYesPrice = true
});
await wsClient.SubscribeAsync(TradeSubscription.ForMarkets("TICKER-ABC"));
await wsClient.SubscribeAsync(new CommunicationsSubscription
{
    SelfOnly = true,
    ShardFactor = 10,
    ShardKey = 3
});

// Process messages
await foreach (var message in wsClient.Messages)
{
    switch (message)
    {
        case OrderBookSnapshot snapshot:
            Console.WriteLine($"Snapshot: {snapshot.Message.MarketTicker}");
            break;
        case OrderBookUpdate update:
            Console.WriteLine($"Delta: ${update.Message.PriceDollars}, {update.Message.DeltaFp}");
            break;
        case TradeUpdate trade:
            Console.WriteLine($"Trade: {trade.Message.CountFp} @ ${trade.Message.YesPriceDollars}");
            break;
        case QuoteExecutedUpdate quote:
            Console.WriteLine($"Quote {quote.Message.QuoteId} executed as order {quote.Message.OrderId}");
            break;
    }
}
```

The authenticated [Pyth value feed](https://docs.kalshi.com/websockets/pyth-value) requires a paid subscription, with pricing and trial terms set by Kalshi. Subscribe with `new PythSubscription { UnderlyingTickers = ["Metal.XAU/USD"] }`, use `["all"]` for all available underlyings, or omit tickers to start empty. `PythValueUpdate` preserves the quoted value as a string; Treasury yield values are percentages, not dollar prices. `PythUnderlyingList` contains recently observed symbols rather than a complete catalog.

Use `UpdatePythSubscriptionAsync` with the server-assigned `sid` for ticker changes and discovery; the returned command ID correlates responses. On reconnect, the initial subscription is replayed, but subsequent ticker updates are not retained. Reapply those changes using the new `sid`. In all-mode, removing an individual ticker does not exclude it; unsubscribe `["all"]` to disable all-mode.

Subscribe to `new CoverMarketLifecycleSubscription()` to receive on-request cover market and event lifecycle updates. The channel covers `KXRFQ` markets and events, does not accept market filters or subscription updates, and emits existing `EventLifecycleUpdate` messages alongside `CoverMarketLifecycleUpdate`. Creation messages omit market title and rules; retrieve those through the market REST endpoint. See the [cover lifecycle documentation](https://docs.kalshi.com/websockets/cover-market-and-event-lifecycle).

## Error Handling

The SDK provides strongly-typed exceptions for different error scenarios:

```csharp
using KalshiSharp.Errors;

try
{
    var market = await client.Markets.GetMarketAsync("INVALID");
}
catch (KalshiNotFoundException)
{
    Console.WriteLine("Market not found");
}
catch (KalshiAuthException)
{
    Console.WriteLine("Invalid credentials");
}
catch (KalshiRateLimitException ex)
{
    Console.WriteLine($"Rate limited, retry after: {ex.RetryAfter}");
}
catch (KalshiValidationException ex)
{
    foreach (var error in ex.ValidationErrors ?? new())
    {
        Console.WriteLine($"{error.Key}: {string.Join(", ", error.Value)}");
    }
}
catch (KalshiException ex)
{
    Console.WriteLine($"API error: {ex.StatusCode} - {ex.Message}");
}
```

## Configuration Options

| Option | Default | Description |
|--------|---------|-------------|
| `ApiKey` | Required | Your Kalshi API key ID |
| `ApiSecret` | Required | Your RSA private key in PEM format |
| `Environment` | `Production` | `Production` or `Demo` |
| `BaseUri` | Auto | Override the destination for both reads and writes |
| `Timeout` | 30s | HTTP request timeout |
| `ClockSkewTolerance` | 30s | Tolerance for timestamp validation |
| `EnableRateLimiting` | true | Enable client-side rate limiting |
| `RateLimits` | Basic tier: read burst 200, write burst 100 | Separate read, unscoped-write, and shard-write token budgets; override after checking account limits |

With the built-in production or demo environment, REST GET requests use Kalshi's dedicated read host and writes use the trading host. Allow outbound HTTPS to both hosts. Setting `BaseUri` sends all REST methods to that URI, which preserves custom proxy and test-server configurations. Request paths and signing are unchanged. See [Kalshi's endpoint documentation](https://docs.kalshi.com/getting_started/api_environments).

## Project Structure

```
KalshiSharp/
├── KalshiSharp/                   # Main SDK library
│   ├── Auth/                      # RSA-PSS request signing
│   ├── Configuration/             # Client options
│   ├── DependencyInjection/       # IServiceCollection extensions
│   ├── Errors/                    # Exception types
│   ├── Http/                      # HTTP client pipeline
│   ├── Models/                    # DTOs and enums
│   │   ├── Enums/
│   │   ├── Requests/
│   │   ├── Responses/
│   │   └── WebSocket/
│   ├── RateLimiting/              # Token bucket limiter
│   ├── Rest/                      # REST API clients
│   │   ├── Exchange/
│   │   ├── Historical/
│   │   ├── Markets/
│   │   ├── Events/
│   │   ├── Orders/
│   │   ├── Portfolio/
│   │   └── Users/
│   ├── Serialization/             # JSON converters
│   └── WebSockets/                # WebSocket client
│       ├── Connections/
│       ├── ReconnectPolicy/
│       └── Subscriptions/
├── KalshiSharp.Tests/             # Unit and integration tests
└── KalshiSharp.Examples/          # Example console app
```

## Running Examples

```bash
# Set credentials via user-secrets (recommended)
cd KalshiSharp.Examples
dotnet user-secrets set "Kalshi:ApiKey" "your-api-key-id"
dotnet user-secrets set "Kalshi:ApiSecret" "-----BEGIN PRIVATE KEY-----
...your PEM key...
-----END PRIVATE KEY-----"

# Or via environment variables (double underscore for nesting)
export KALSHI__APIKEY="your-api-key-id"
export KALSHI__APISECRET="-----BEGIN PRIVATE KEY-----..."

# Run specific example
dotnet run --project KalshiSharp.Examples -- exchange
dotnet run --project KalshiSharp.Examples -- markets
dotnet run --project KalshiSharp.Examples -- order
dotnet run --project KalshiSharp.Examples -- websocket

# Run all examples
dotnet run --project KalshiSharp.Examples -- all
```

Example scenarios include exchange status, market discovery, V2 order placement, portfolio fills,
and WebSocket market streams. These examples are intentionally small so they can be copied into
new .NET console apps or services.

## Requirements

- .NET 8.0 or later
- Valid Kalshi API credentials (obtain from [Kalshi API Settings](https://kalshi.com/account/api))

## License

MIT
