using System.Text;
using System.Text.Json;
using FluentAssertions;
using KalshiSharp.Auth;
using KalshiSharp.Models.Enums;
using KalshiSharp.Models.Requests;
using KalshiSharp.Models.Responses;
using KalshiSharp.Models.WebSocket;
using KalshiSharp.Rest;
using KalshiSharp.Rest.Events;
using KalshiSharp.Rest.Exchange;
using KalshiSharp.Rest.Markets;
using KalshiSharp.Rest.Orders;
using KalshiSharp.Rest.Portfolio;
using KalshiSharp.Rest.Users;
using KalshiSharp.Serialization;
using Xunit;

namespace KalshiSharp.Tests.Compatibility;

public sealed class PublishedApiCompatibilityTests
{
    [Fact]
    public void LegacyRootClientImplementation_UsesDefaultForNewCapability()
    {
        IKalshiClient client = new LegacyRootClient();

        client.Communications.Should().BeNull();
        client.Incentives.Should().BeNull();
        client.CfBenchmarks.Should().BeNull();
        client.Multivariate.Should().BeNull();
        client.OrderGroups.Should().BeNull();
    }

    [Fact]
    public void RetiredIntegerOrderAndTradeMembers_AreNotPublished()
    {
        var orderMembers = typeof(OrderResponse).GetProperties().Select(property => property.Name);
        var tradeMembers = typeof(TradeResponse).GetProperties().Select(property => property.Name);

        orderMembers.Should().NotContain([
            "YesPrice",
            "NoPrice",
            "FillCount",
            "RemainingCount",
            "InitialCount",
            "TakerFees",
            "MakerFees",
            "TakerFillCost",
            "MakerFillCost"
        ]);
        tradeMembers.Should().NotContain(["YesPrice", "NoPrice", "Count"]);
    }

    [Fact]
    public void CanonicalRequestBuilder_PreservesPublishedFormat()
    {
        var result = CanonicalRequestBuilder.Build(
            1704067200000,
            "get",
            "/trade-api/v2/markets?limit=10",
            ReadOnlySpan<byte>.Empty);

        Encoding.UTF8.GetString(result).Should()
            .Be("1704067200000\nGET\n/trade-api/v2/markets?limit=10\n");
    }

#pragma warning disable CS0618 // Deliberately verify the published legacy compatibility signer.
    [Fact]
    public void HmacSigner_PreservesPublishedGoldenVector()
    {
        using var signer = new HmacSha256RequestSigner("test-api-key", "test-secret-key");
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "https://api.kalshi.com/trade-api/v2/exchange/status");

        signer.Sign(
            request,
            ReadOnlySpan<byte>.Empty,
            DateTimeOffset.FromUnixTimeMilliseconds(1704067200000));

        request.Headers.GetValues(HmacSha256RequestSigner.AccessSignatureHeader)
            .Should().ContainSingle().Which
            .Should().Be("IGeDgqtsFwD/eG58ZzylEmsVa/PMK+C4cksICcq7VeQ=");
    }
#pragma warning restore CS0618

    [Fact]
    public void EventQuery_SupportsPublishedAndCurrentFilters()
    {
        var legacy = new EventQuery
        {
            Status = MarketStatus.Active,
            WithNestedMarkets = "true"
        };
        var current = new EventQuery
        {
            EventStatus = EventStatus.Open,
            IncludeNestedMarkets = true
        };

        legacy.ToQueryString().Should().Be("?status=active&with_nested_markets=true");
        current.ToQueryString().Should().Be("?status=open&with_nested_markets=true");
    }

    [Fact]
    public void EventResponse_CurrentWireShape_PopulatesPublishedAliases()
    {
        const string json = """
            {
              "event_ticker": "EVENT-1",
              "title": "Event",
              "sub_title": "Subtitle",
              "category": "test",
              "mutually_exclusive": true,
              "collateral_return_type": "binary"
            }
            """;

        var response = JsonSerializer.Deserialize<EventResponse>(json, KalshiJsonOptions.Default)!;

        response.Subtitle.Should().Be("Subtitle");
        response.SubTitle.Should().Be("Subtitle");
        response.MutuallyExclusive.Should().Be("true");
        response.IsMutuallyExclusive.Should().BeTrue();
    }

    [Fact]
    public void PublishedWebSocketMembers_RemainUsable()
    {
        WebSocketMessage heartbeat = new HeartbeatMessage
        {
            Id = 42,
            Sequence = 7,
            Timestamp = 1704067200000
        };
        var update = new OrderBookUpdate
        {
            MarketTicker = "MARKET-1",
            Price = 50,
            Delta = -2,
            Side = "yes",
            Message = new OrderBookUpdate.MessageBody
            {
                MarketTicker = "MARKET-1",
                MarketId = "market-id",
                Side = "yes"
            }
        };
        var trade = new TradeUpdate
        {
            TradeId = "trade-1",
            MarketTicker = "MARKET-1",
            Side = OrderSide.Yes,
            YesPrice = 50,
            NoPrice = 50,
            Count = 1,
            CreatedTimeMs = 1704067200000,
            Message = new TradeUpdate.MessageBody
            {
                TradeId = "trade-1",
                MarketTicker = "MARKET-1"
            }
        };

        heartbeat.TimestampUtc.Should().Be(DateTimeOffset.FromUnixTimeMilliseconds(1704067200000));
        update.IsYesSide.Should().BeTrue();
        trade.CreatedTime.Should().Be(DateTimeOffset.FromUnixTimeMilliseconds(1704067200000));
    }

    [Fact]
    public async Task LegacyV2OrderClient_DefaultsNewCancelAllCapability()
    {
        IOrderClientV2 client = new LegacyV2OrderClient();

        var action = () => client.CancelAllOrdersAsync();

        await action.Should().ThrowAsync<NotSupportedException>();
    }

    private sealed class LegacyRootClient : IKalshiClient
    {
        public IExchangeClient Exchange => null!;
        public IMarketClient Markets => null!;
        public IEventClient Events => null!;
        public IOrderClient Orders => null!;
        public IPortfolioClient Portfolio => null!;
        public IUserClient Users => null!;

        public void Dispose()
        {
        }
    }

    private sealed class LegacyV2OrderClient : IOrderClientV2
    {
        public Task<CreateOrderResponseV2> CreateOrderAsync(
            CreateOrderRequestV2 request,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<CancelOrderResponseV2> CancelOrderAsync(
            string orderId,
            CancelOrderQueryV2? query = null,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<AmendOrderResponseV2> AmendOrderAsync(
            string orderId,
            AmendOrderRequestV2 request,
            int? subaccount = null,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
