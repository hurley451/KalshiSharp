using System.Globalization;
using FluentAssertions;
using KalshiSharp.Auth;
using KalshiSharp.Tests.Auth;
using KalshiSharp.Configuration;
using KalshiSharp.Errors;
using KalshiSharp.Http;
using KalshiSharp.Models.Enums;
using KalshiSharp.Models.Requests;
using KalshiSharp.Rest.Orders;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;
using Xunit;

namespace KalshiSharp.Tests.Orders;

/// <summary>
/// HTTP contract tests for the Order client.
/// </summary>
public sealed class OrderClientTests : IDisposable
{
    private readonly WireMockServer _server;
    private readonly OrderClient _client;
    private readonly OrderClientV2 _clientV2;
    private readonly IKalshiRequestSigner _signer;

    public OrderClientTests()
    {
        _server = WireMockServer.Start();

        var options = Options.Create(new KalshiClientOptions
        {
            ApiKey = "test-api-key",
            ApiSecret = "test-api-secret",
            BaseUri = new Uri(_server.Url!),
            Timeout = TimeSpan.FromSeconds(5)
        });

        _signer = new MockRequestSigner(options.Value.ApiKey, options.Value.ApiSecret);
        var clock = new SystemClock();

        var signingHandler = new SigningDelegatingHandler(
            _signer,
            clock,
            NullLogger<SigningDelegatingHandler>.Instance)
        {
            InnerHandler = new HttpClientHandler()
        };

        var httpClient = new HttpClient(signingHandler);
        var kalshiHttpClient = new KalshiHttpClient(
            httpClient,
            options,
            NullLogger<KalshiHttpClient>.Instance);

        _client = new OrderClient(kalshiHttpClient);
        _clientV2 = new OrderClientV2(kalshiHttpClient);
    }

    public void Dispose()
    {
        _server.Dispose();
        (_signer as IDisposable)?.Dispose();
    }

    [Fact]
    public async Task CreateOrderAsync_ReturnsCreatedOrder()
    {
        // Arrange
        _server.Given(Request.Create()
                .WithPath("/trade-api/v2/portfolio/orders")
                .WithBody(body => body != null && body.Contains("\"ticker\"") && body.Contains("\"MARKET-ABC\""))
                .UsingPost())
            .RespondWith(Response.Create()
                .WithStatusCode(201)
                .WithHeader("Content-Type", "application/json")
                .WithBody("""
                {
                    "order_id": "order-12345",
                    "ticker": "MARKET-ABC",
                    "side": "yes",
                    "type": "limit",
                    "status": "resting",
                    "action": "buy",
                    "fill_count_fp": "0.00",
                    "initial_count_fp": "10.00",
                    "remaining_count_fp": "10.00",
                    "yes_price_dollars": "0.5500",
                    "no_price_dollars": "0.4500",
                    "time_in_force": "gtc",
                    "created_time": 1704067200000
                }
                """));

        var request = new CreateOrderRequest
        {
            Ticker = "MARKET-ABC",
            Side = OrderSide.Yes,
            Action = "buy",
            Count = 10,
            Type = OrderType.Limit,
            YesPrice = 55
        };

        // Act
        var result = await _client.CreateOrderAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.OrderId.Should().Be("order-12345");
        result.Ticker.Should().Be("MARKET-ABC");
        result.Side.Should().Be(OrderSide.Yes);
        result.Type.Should().Be(OrderType.Limit);
        result.Status.Should().Be(OrderStatus.Resting);
        result.Action.Should().Be("buy");
        result.InitialCountFp.Should().Be("10.00");
        result.RemainingCountFp.Should().Be("10.00");
        result.YesPriceDollars.Should().Be("0.5500");
        result.NoPriceDollars.Should().Be("0.4500");
    }

    [Fact]
    public async Task CreateOrderAsync_WithNullRequest_ThrowsArgumentNullException()
    {
        // Act & Assert
        await Assert.ThrowsAsync<ArgumentNullException>(() => _client.CreateOrderAsync(null!));
    }

    [Fact]
    public async Task CreateOrderAsync_WithValidationError_ThrowsValidationException()
    {
        // Arrange
        _server.Given(Request.Create()
                .WithPath("/trade-api/v2/portfolio/orders")
                .UsingPost())
            .RespondWith(Response.Create()
                .WithStatusCode(422)
                .WithHeader("Content-Type", "application/json")
                .WithBody("""{"code":"validation_error","message":"Invalid order","errors":{"count":["must be positive"]}}"""));

        var request = new CreateOrderRequest
        {
            Ticker = "MARKET-ABC",
            Side = OrderSide.Yes,
            Action = "buy",
            Count = -1,
            Type = OrderType.Limit,
            YesPrice = 55
        };

        // Act & Assert
        var exception = await Assert.ThrowsAsync<KalshiValidationException>(
            () => _client.CreateOrderAsync(request));

        exception.ValidationErrors.Should().ContainKey("count");
    }

    [Fact]
    public async Task AmendOrderAsync_ReturnsUpdatedOrder()
    {
        // Arrange
        const string orderId = "order-12345";
        _server.Given(Request.Create()
                .WithPath($"/trade-api/v2/portfolio/orders/{orderId}")
                .UsingPut())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "application/json")
                .WithBody("""
                {
                    "order_id": "order-12345",
                    "ticker": "MARKET-ABC",
                    "side": "yes",
                    "type": "limit",
                    "status": "resting",
                    "action": "buy",
                    "fill_count_fp": "0.00",
                    "initial_count_fp": "15.00",
                    "remaining_count_fp": "15.00",
                    "yes_price_dollars": "0.6000",
                    "no_price_dollars": "0.4000",
                    "time_in_force": "gtc",
                    "created_time": 1704067200000,
                    "last_update_time": 1704067300000
                }
                """));

        var request = new AmendOrderRequest
        {
            Price = 60,
            Count = 15
        };

        // Act
        var result = await _client.AmendOrderAsync(orderId, request);

        // Assert
        result.Should().NotBeNull();
        result.OrderId.Should().Be("order-12345");
        result.InitialCountFp.Should().Be("15.00");
        result.YesPriceDollars.Should().Be("0.6000");
        result.LastUpdateTime.Should().NotBeNull();
    }

    [Fact]
    public async Task AmendOrderAsync_WithEmptyOrderId_ThrowsArgumentException()
    {
        // Arrange
        var request = new AmendOrderRequest { Price = 60 };

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() => _client.AmendOrderAsync("", request));
        await Assert.ThrowsAsync<ArgumentException>(() => _client.AmendOrderAsync("   ", request));
    }

    [Fact]
    public async Task AmendOrderAsync_WithNullRequest_ThrowsArgumentNullException()
    {
        // Act & Assert
        await Assert.ThrowsAsync<ArgumentNullException>(() => _client.AmendOrderAsync("order-123", null!));
    }

    [Fact]
    public async Task CancelOrderAsync_ReturnsCancelledOrder()
    {
        // Arrange
        const string orderId = "order-12345";
        _server.Given(Request.Create()
                .WithPath($"/trade-api/v2/portfolio/orders/{orderId}")
                .UsingDelete())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "application/json")
                .WithBody("""
                {
                    "order_id": "order-12345",
                    "ticker": "MARKET-ABC",
                    "side": "yes",
                    "type": "limit",
                    "status": "canceled",
                    "action": "buy",
                    "fill_count_fp": "0.00",
                    "initial_count_fp": "10.00",
                    "remaining_count_fp": "10.00",
                    "yes_price_dollars": "0.5500",
                    "no_price_dollars": "0.4500",
                    "time_in_force": "gtc",
                    "created_time": 1704067200000,
                    "last_update_time": 1704067200000
                }
                """));

        // Act
        var result = await _client.CancelOrderAsync(orderId);

        // Assert
        result.Should().NotBeNull();
        result.OrderId.Should().Be("order-12345");
        result.Status.Should().Be(OrderStatus.Canceled);
    }

    [Fact]
    public async Task CancelOrderAsync_WithEmptyOrderId_ThrowsArgumentException()
    {
        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() => _client.CancelOrderAsync(""));
        await Assert.ThrowsAsync<ArgumentException>(() => _client.CancelOrderAsync("   "));
    }

    [Fact]
    public async Task CancelOrderAsync_WithNotFound_ThrowsNotFoundException()
    {
        // Arrange
        _server.Given(Request.Create()
                .WithPath("/trade-api/v2/portfolio/orders/nonexistent-order")
                .UsingDelete())
            .RespondWith(Response.Create()
                .WithStatusCode(404)
                .WithHeader("Content-Type", "application/json")
                .WithBody("""{"code":"not_found","message":"Order not found"}"""));

        // Act & Assert
        var exception = await Assert.ThrowsAsync<KalshiNotFoundException>(
            () => _client.CancelOrderAsync("nonexistent-order"));

        exception.ErrorCode.Should().Be("not_found");
    }

    [Fact]
    public async Task GetOrderAsync_ReturnsOrder()
    {
        // Arrange
        const string orderId = "order-12345";
        _server.Given(Request.Create()
                .WithPath($"/trade-api/v2/portfolio/orders/{orderId}")
                .UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "application/json")
                .WithBody("""
                {
                    "order": {
                        "order_id": "order-12345",
                        "client_order_id": "client-order-abc",
                        "ticker": "MARKET-ABC",
                        "side": "no",
                        "type": "market",
                        "status": "executed",
                        "action": "sell",
                        "fill_count_fp": "5.00",
                        "initial_count_fp": "5.00",
                        "remaining_count_fp": "0.00",
                        "yes_price_dollars": "0.4500",
                        "no_price_dollars": "0.5500",
                        "time_in_force": "ioc",
                        "created_time": 1704067200000
                    }
                }
                """));

        // Act
        var result = await _client.GetOrderAsync(orderId);

        // Assert
        result.Should().NotBeNull();
        result.OrderId.Should().Be("order-12345");
        result.ClientOrderId.Should().Be("client-order-abc");
        result.Ticker.Should().Be("MARKET-ABC");
        result.Side.Should().Be(OrderSide.No);
        result.Type.Should().Be(OrderType.Market);
        result.Status.Should().Be(OrderStatus.Executed);
        result.Action.Should().Be("sell");
        result.InitialCountFp.Should().Be("5.00");
        result.RemainingCountFp.Should().Be("0.00");
        result.FillCountFp.Should().Be("5.00");
    }

    [Fact]
    public async Task GetOrderAsync_WithEmptyOrderId_ThrowsArgumentException()
    {
        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() => _client.GetOrderAsync(""));
    }

    [Fact]
    public async Task GetOrderAsync_WithNotFound_ThrowsNotFoundException()
    {
        // Arrange
        _server.Given(Request.Create()
                .WithPath("/trade-api/v2/portfolio/orders/invalid-order")
                .UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(404)
                .WithHeader("Content-Type", "application/json")
                .WithBody("""{"code":"not_found","message":"Order not found"}"""));

        // Act & Assert
        await Assert.ThrowsAsync<KalshiNotFoundException>(
            () => _client.GetOrderAsync("invalid-order"));
    }

    [Fact]
    public async Task ListOrdersAsync_WithNoParameters_ReturnsOrders()
    {
        // Arrange
        _server.Given(Request.Create()
                .WithPath("/trade-api/v2/portfolio/orders")
                .UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "application/json")
                .WithBody("""
                {
                    "orders": [
                        {
                            "order_id": "order-001",
                            "ticker": "MARKET-1",
                            "side": "yes",
                            "type": "limit",
                            "status": "resting",
                            "action": "buy",
                            "fill_count_fp": "5.00",
                            "initial_count_fp": "10.00",
                            "remaining_count_fp": "5.00",
                            "yes_price_dollars": "0.5000",
                            "no_price_dollars": "0.5000",
                            "time_in_force": "gtc",
                            "created_time": 1704067200000
                        },
                        {
                            "order_id": "order-002",
                            "ticker": "MARKET-2",
                            "side": "no",
                            "type": "limit",
                            "status": "resting",
                            "action": "buy",
                            "fill_count_fp": "0.00",
                            "initial_count_fp": "20.00",
                            "remaining_count_fp": "20.00",
                            "yes_price_dollars": "0.4000",
                            "no_price_dollars": "0.6000",
                            "time_in_force": "gtc",
                            "created_time": 1704067300000
                        }
                    ],
                    "cursor": "next-page-cursor"
                }
                """));

        // Act
        var result = await _client.ListOrdersAsync();

        // Assert
        result.Should().NotBeNull();
        result.Items.Should().HaveCount(2);
        result.Items[0].OrderId.Should().Be("order-001");
        result.Items[0].FillCountFp.Should().Be("5.00");
        result.Items[1].OrderId.Should().Be("order-002");
        result.Cursor.Should().Be("next-page-cursor");
        result.HasMore.Should().BeTrue();
    }

    [Fact]
    public async Task ListOrdersAsync_WithQuery_AppliesFilters()
    {
        // Arrange
        _server.Given(Request.Create()
                .WithPath("/trade-api/v2/portfolio/orders")
                .WithParam("status", "resting")
                .WithParam("ticker", "MARKET-XYZ")
                .WithParam("limit", "50")
                .UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "application/json")
                .WithBody("""
                {
                    "orders": [],
                    "cursor": null
                }
                """));

        var query = new OrderQuery
        {
            Status = OrderStatus.Resting,
            Ticker = "MARKET-XYZ",
            Limit = 50
        };

        // Act
        var result = await _client.ListOrdersAsync(query);

        // Assert
        result.Should().NotBeNull();
        result.Items.Should().BeEmpty();
        result.HasMore.Should().BeFalse();
    }

    [Fact]
    public async Task ListOrdersAsync_WithCursor_FetchesNextPage()
    {
        // Arrange
        _server.Given(Request.Create()
                .WithPath("/trade-api/v2/portfolio/orders")
                .WithParam("cursor", "page-2-cursor")
                .UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "application/json")
                .WithBody("""
                {
                    "orders": [
                        {
                            "order_id": "order-003",
                            "ticker": "MARKET-3",
                            "side": "yes",
                            "type": "limit",
                            "status": "canceled",
                            "action": "buy",
                            "fill_count_fp": "0.00",
                            "initial_count_fp": "5.00",
                            "remaining_count_fp": "5.00",
                            "yes_price_dollars": "0.7000",
                            "no_price_dollars": "0.3000",
                            "time_in_force": "gtc",
                            "created_time": 1704067400000
                        }
                    ],
                    "cursor": null
                }
                """));

        var query = new OrderQuery { Cursor = "page-2-cursor" };

        // Act
        var result = await _client.ListOrdersAsync(query);

        // Assert
        result.Should().NotBeNull();
        result.Items.Should().HaveCount(1);
        result.Items[0].OrderId.Should().Be("order-003");
        result.Items[0].Status.Should().Be(OrderStatus.Canceled);
        result.HasMore.Should().BeFalse();
    }

    [Fact]
    public async Task ListOrdersAsync_WithEventTickerFilter_AppliesFilter()
    {
        // Arrange
        _server.Given(Request.Create()
                .WithPath("/trade-api/v2/portfolio/orders")
                .WithParam("event_ticker", "EVENT-123")
                .UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "application/json")
                .WithBody("""
                {
                    "orders": [],
                    "cursor": null
                }
                """));

        var query = new OrderQuery { EventTicker = "EVENT-123" };

        // Act
        var result = await _client.ListOrdersAsync(query);

        // Assert
        result.Should().NotBeNull();
    }

    [Fact]
    public async Task CreateOrderAsync_WithClientOrderId_IncludesInRequest()
    {
        // Arrange
        _server.Given(Request.Create()
                .WithPath("/trade-api/v2/portfolio/orders")
                .WithBody(body => body != null && body.Contains("\"client_order_id\"") && body.Contains("\"my-custom-id\""))
                .UsingPost())
            .RespondWith(Response.Create()
                .WithStatusCode(201)
                .WithHeader("Content-Type", "application/json")
                .WithBody("""
                {
                    "order_id": "order-99999",
                    "client_order_id": "my-custom-id",
                    "ticker": "MARKET-TEST",
                    "side": "yes",
                    "type": "limit",
                    "status": "resting",
                    "action": "buy",
                    "fill_count_fp": "0.00",
                    "initial_count_fp": "1.00",
                    "remaining_count_fp": "1.00",
                    "yes_price_dollars": "0.5000",
                    "no_price_dollars": "0.5000",
                    "time_in_force": "gtc",
                    "created_time": 1704067200000
                }
                """));

        var request = new CreateOrderRequest
        {
            Ticker = "MARKET-TEST",
            Side = OrderSide.Yes,
            Action = "buy",
            Count = 1,
            Type = OrderType.Limit,
            YesPrice = 50,
            ClientOrderId = "my-custom-id"
        };

        // Act
        var result = await _client.CreateOrderAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.ClientOrderId.Should().Be("my-custom-id");
    }

    [Fact]
    public async Task CreateOrderAsync_WithAuthError_ThrowsAuthException()
    {
        // Arrange
        _server.Given(Request.Create()
                .WithPath("/trade-api/v2/portfolio/orders")
                .UsingPost())
            .RespondWith(Response.Create()
                .WithStatusCode(401)
                .WithHeader("Content-Type", "application/json")
                .WithBody("""{"code":"unauthorized","message":"Invalid API key"}"""));

        var request = new CreateOrderRequest
        {
            Ticker = "MARKET-ABC",
            Side = OrderSide.Yes,
            Action = "buy",
            Count = 10,
            Type = OrderType.Limit,
            YesPrice = 55
        };

        // Act & Assert
        var exception = await Assert.ThrowsAsync<KalshiAuthException>(
            () => _client.CreateOrderAsync(request));

        exception.ErrorCode.Should().Be("unauthorized");
    }

    [Fact]
    public async Task CreateOrderV2Async_UsesCurrentEventOrderContract()
    {
        _server.Given(Request.Create()
                .WithPath("/trade-api/v2/portfolio/events/orders")
                .WithBody(body => body is not null
                    && body.Contains("\"side\":\"bid\"")
                    && body.Contains("\"count\":\"10.00\"")
                    && body.Contains("\"price\":\"0.5600\"")
                    && body.Contains("\"time_in_force\":\"good_till_canceled\"")
                    && body.Contains("\"exchange_index\":-1"))
                .UsingPost())
            .RespondWith(Response.Create()
                .WithStatusCode(201)
                .WithHeader("Content-Type", "application/json")
                .WithBody("""
                {
                    "order_id": "order-v2",
                    "client_order_id": "client-v2",
                    "fill_count": "0.00",
                    "remaining_count": "10.00",
                    "ts_ms": 1755600000123
                }
                """));

        var result = await _clientV2.CreateOrderAsync(new CreateOrderRequestV2
        {
            Ticker = "MARKET-ABC",
            ClientOrderId = "client-v2",
            Side = OrderBookSide.Bid,
            Count = "10.00",
            Price = "0.5600",
            TimeInForce = EventOrderTimeInForce.GoodTillCanceled,
            SelfTradePreventionType = SelfTradePreventionType.TakerAtCross,
            ExchangeIndex = -1
        });

        result.OrderId.Should().Be("order-v2");
        result.RemainingCount.Should().Be("10.00");
        result.TsMs.Should().Be(1755600000123);
    }

    [Fact]
    public async Task CancelOrderV2Async_AutoRouteIncludesMarketTicker()
    {
        _server.Given(Request.Create()
                .WithPath("/trade-api/v2/portfolio/events/orders/order-v2")
                .WithParam("exchange_index", "-1")
                .WithParam("market_ticker", "MARKET-ABC")
                .UsingDelete())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "application/json")
                .WithBody("""
                {
                    "order_id": "order-v2",
                    "reduced_by": "10.00",
                    "ts_ms": 1755600001123
                }
                """));

        var result = await _clientV2.CancelOrderAsync("order-v2", new CancelOrderQueryV2
        {
            ExchangeIndex = -1,
            MarketTicker = "MARKET-ABC"
        });

        result.OrderId.Should().Be("order-v2");
        result.ReducedBy.Should().Be("10.00");
    }

    [Fact]
    public void CancelOrderV2Query_AutoRouteRequiresMarketTicker()
    {
        var query = new CancelOrderQueryV2 { ExchangeIndex = -1 };

        var act = query.ToQueryString;

        act.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(1790995200L)]
    public async Task AmendOrderV2Async_CanUpdateExpirationTime(long expirationTime)
    {
        _server.Given(Request.Create()
                .WithPath("/trade-api/v2/portfolio/events/orders/order-v2/amend")
                .WithParam("subaccount", "0")
                .WithBody(body => body is not null
                    && body.Contains("\"ticker\":\"MARKET-ABC\"")
                    && body.Contains("\"side\":\"bid\"")
                    && body.Contains("\"price\":\"0.4500\"")
                    && body.Contains("\"count\":\"12.00\"")
                    && body.Contains($"\"expiration_time\":{expirationTime.ToString(CultureInfo.InvariantCulture)}")
                    && body.Contains("\"exchange_index\":1"))
                .UsingPost())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "application/json")
                .WithBody("""
                {
                    "order_id": "order-v2",
                    "remaining_count": "12.00",
                    "ts_ms": 1755600003123
                }
                """));

        var result = await _clientV2.AmendOrderAsync("order-v2", new AmendOrderRequestV2
        {
            Ticker = "MARKET-ABC",
            Side = OrderBookSide.Bid,
            Price = "0.4500",
            Count = "12.00",
            ExpirationTime = expirationTime,
            ExchangeIndex = 1
        }, subaccount: 0);

        result.OrderId.Should().Be("order-v2");
        result.RemainingCount.Should().Be("12.00");
        result.TsMs.Should().Be(1755600003123);
    }

    [Theory]
    [InlineData(null, "12.00")]
    [InlineData("", "12.00")]
    [InlineData(" ", "12.00")]
    [InlineData("0.4500", null)]
    [InlineData("0.4500", "")]
    [InlineData("0.4500", " ")]
    public void AmendOrderV2Async_RequiresPriceAndCount(string? price, string? count)
    {
        var request = new AmendOrderRequestV2
        {
            Ticker = "MARKET-ABC",
            Side = OrderBookSide.Bid,
            Price = price,
            Count = count!
        };

        Action act = () => _clientV2.AmendOrderAsync("order-v2", request);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public async Task AmendOrderV2Async_WithPrice_SerializesPrice()
    {
        _server.Given(Request.Create()
                .WithPath("/trade-api/v2/portfolio/events/orders/order-v2-price/amend")
                .WithBody(body => body is not null
                    && body.Contains("\"price\":\"0.5700\""))
                .UsingPost())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "application/json")
                .WithBody("""
                {
                    "order_id": "order-v2-price",
                    "remaining_count": "12.00",
                    "ts_ms": 1755600003123
                }
                """));

        var result = await _clientV2.AmendOrderAsync("order-v2-price", new AmendOrderRequestV2
        {
            Ticker = "MARKET-ABC",
            Side = OrderBookSide.Bid,
            Price = "0.5700",
            Count = "12.00"
        });

        result.OrderId.Should().Be("order-v2-price");
    }

    [Fact]
    public async Task DecreaseOrderV2Async_ReduceBy_UsesCurrentContract()
    {
        _server.Given(Request.Create()
                .WithPath("/trade-api/v2/portfolio/events/orders/order-v2/decrease")
                .WithParam("subaccount", "0")
                .WithBody(body => body is not null
                    && body.Contains("\"reduce_by\":\"2.00\"")
                    && body.Contains("\"exchange_index\":1")
                    && !body.Contains("reduce_to"))
                .UsingPost())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "application/json")
                .WithBody("""
                {
                    "order_id": "order-v2",
                    "client_order_id": "client-v2",
                    "remaining_count": "8.00",
                    "ts_ms": 1755600002123
                }
                """));

        var result = await _clientV2.DecreaseOrderAsync("order-v2", new DecreaseOrderRequestV2
        {
            ReduceBy = "2.00",
            ExchangeIndex = 1
        }, subaccount: 0);

        result.OrderId.Should().Be("order-v2");
        result.ClientOrderId.Should().Be("client-v2");
        result.RemainingCount.Should().Be("8.00");
        result.TsMs.Should().Be(1755600002123);
    }

    [Fact]
    public async Task DecreaseOrderV2Async_ReduceTo_SupportsAutoRouting()
    {
        _server.Given(Request.Create()
                .WithPath("/trade-api/v2/portfolio/events/orders/order-v2/decrease")
                .WithBody(body => body is not null
                    && body.Contains("\"reduce_to\":\"4.00\"")
                    && body.Contains("\"exchange_index\":-1")
                    && body.Contains("\"market_ticker\":\"MARKET-ABC\"")
                    && !body.Contains("reduce_by"))
                .UsingPost())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "application/json")
                .WithBody("""
                {
                    "order_id": "order-v2",
                    "remaining_count": "4.00",
                    "ts_ms": 1755600003123
                }
                """));

        var result = await _clientV2.DecreaseOrderAsync("order-v2", new DecreaseOrderRequestV2
        {
            ReduceTo = "4.00",
            ExchangeIndex = -1,
            MarketTicker = "MARKET-ABC"
        });

        result.RemainingCount.Should().Be("4.00");
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("1.00", "2.00")]
    public async Task DecreaseOrderV2Async_RequiresExactlyOneReduction(string? reduceBy, string? reduceTo)
    {
        var request = new DecreaseOrderRequestV2
        {
            ReduceBy = reduceBy,
            ReduceTo = reduceTo
        };

        var act = () => _clientV2.DecreaseOrderAsync("order-v2", request);

        await act.Should().ThrowAsync<ArgumentException>()
            .WithMessage("Exactly one of ReduceBy or ReduceTo must be provided.*");
    }

    [Fact]
    public async Task BatchCreateOrdersV2Async_UsesCurrentContract()
    {
        _server.Given(Request.Create()
                .WithPath("/trade-api/v2/portfolio/events/orders/batched")
                .WithBody(body => body is not null
                    && body.Contains("\"orders\":[")
                    && body.Contains("\"client_order_id\":\"client-1\"")
                    && body.Contains("\"subaccount\":2")
                    && body.Contains("\"exchange_index\":1"))
                .UsingPost())
            .RespondWith(Response.Create()
                .WithStatusCode(201)
                .WithHeader("Content-Type", "application/json")
                .WithBody("""
                {
                    "orders": [
                        {
                            "order_id": "order-1",
                            "client_order_id": "client-1",
                            "fill_count": "0.00",
                            "remaining_count": "10.00",
                            "ts_ms": 1755600004123
                        },
                        {
                            "order_id": "order-2",
                            "client_order_id": "client-2",
                            "fill_count": "5.00",
                            "remaining_count": "0.00",
                            "average_fill_price": "0.5800",
                            "average_fee_paid": "0.0012",
                            "ts_ms": 1755600004124
                        }
                    ]
                }
                """));

        var result = await _clientV2.BatchCreateOrdersAsync(new BatchCreateOrdersRequestV2
        {
            Orders =
            [
                new CreateOrderRequestV2
                {
                    Ticker = "MARKET-ABC",
                    ClientOrderId = "client-1",
                    Side = OrderBookSide.Bid,
                    Count = "10.00",
                    Price = "0.5600",
                    TimeInForce = EventOrderTimeInForce.GoodTillCanceled,
                    SelfTradePreventionType = SelfTradePreventionType.TakerAtCross,
                    Subaccount = 2,
                    ExchangeIndex = 1
                },
                new CreateOrderRequestV2
                {
                    Ticker = "MARKET-ABC",
                    ClientOrderId = "client-2",
                    Side = OrderBookSide.Ask,
                    Count = "5.00",
                    Price = "0.5800",
                    TimeInForce = EventOrderTimeInForce.ImmediateOrCancel,
                    SelfTradePreventionType = SelfTradePreventionType.Maker,
                    Subaccount = 2,
                    ExchangeIndex = 1
                }
            ]
        });

        result.Orders.Should().HaveCount(2);
        result.Orders[1].AverageFillPrice.Should().Be("0.5800");
        result.Orders[1].AverageFeePaid.Should().Be("0.0012");
    }

    [Fact]
    public async Task BatchCancelOrdersV2Async_UsesCurrentContract()
    {
        _server.Given(Request.Create()
                .WithPath("/trade-api/v2/portfolio/events/orders/batched")
                .WithBody(body => body is not null
                    && body.Contains("\"order_id\":\"order-1\"")
                    && body.Contains("\"subaccount\":0")
                    && body.Contains("\"exchange_index\":1"))
                .UsingDelete())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "application/json")
                .WithBody("""
                {
                    "orders": [
                        {
                            "order_id": "order-1",
                            "client_order_id": "client-1",
                            "reduced_by": "10.00",
                            "ts_ms": 1755600005123
                        },
                        {
                            "order_id": "order-2",
                            "client_order_id": "client-2",
                            "reduced_by": "5.00",
                            "ts_ms": 1755600005124
                        }
                    ]
                }
                """));

        var result = await _clientV2.BatchCancelOrdersAsync(new BatchCancelOrdersRequestV2
        {
            Orders =
            [
                new BatchCancelOrderItemV2
                {
                    OrderId = "order-1",
                    Subaccount = 0,
                    ExchangeIndex = 1
                },
                new BatchCancelOrderItemV2
                {
                    OrderId = "order-2",
                    Subaccount = 0,
                    ExchangeIndex = 1
                }
            ]
        });

        result.Orders.Should().HaveCount(2);
        result.Orders[0].ReducedBy.Should().Be("10.00");
        result.Orders[1].TsMs.Should().Be(1755600005124);
    }

    [Fact]
    public async Task CancelAllOrdersV2Async_OmitsSubaccountByDefault()
    {
        _server.Given(Request.Create()
                .WithPath("/trade-api/v2/portfolio/events/orders")
                .WithBody(body => string.IsNullOrEmpty(body))
                .UsingDelete())
            .RespondWith(Response.Create().WithStatusCode(204));

        var action = () => _clientV2.CancelAllOrdersAsync();

        await action.Should().NotThrowAsync();

        var requestMessage = _server.LogEntries.Should().ContainSingle().Which.RequestMessage;
        requestMessage.Should().NotBeNull();
        var request = requestMessage!;
        request.RawQuery.Should().BeNullOrEmpty();
        request.Body.Should().BeNullOrEmpty();
    }

    [Fact]
    public async Task CancelAllOrdersV2Async_AppliesSubaccountFilter()
    {
        _server.Given(Request.Create()
                .WithPath("/trade-api/v2/portfolio/events/orders")
                .WithParam("subaccount", "3")
                .WithBody(body => string.IsNullOrEmpty(body))
                .UsingDelete())
            .RespondWith(Response.Create().WithStatusCode(204));

        var action = () => _clientV2.CancelAllOrdersAsync(subaccount: 3);

        await action.Should().NotThrowAsync();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(63)]
    public async Task CancelAllOrdersV2Async_AcceptsBoundarySubaccounts(int subaccount)
    {
        _server.Given(Request.Create()
                .WithPath("/trade-api/v2/portfolio/events/orders")
                .WithParam("subaccount", subaccount.ToString(CultureInfo.InvariantCulture))
                .WithBody(body => string.IsNullOrEmpty(body))
                .UsingDelete())
            .RespondWith(Response.Create().WithStatusCode(204));

        var action = () => _clientV2.CancelAllOrdersAsync(subaccount);

        await action.Should().NotThrowAsync();
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(64)]
    public async Task CancelAllOrdersV2Async_RejectsInvalidSubaccounts(int subaccount)
    {
        var action = () => _clientV2.CancelAllOrdersAsync(subaccount);

        await action.Should().ThrowAsync<ArgumentOutOfRangeException>()
            .WithMessage("Subaccount must be between 0 and 63.*");
    }

    [Fact]
    public async Task GetOrderAsync_CurrentPayload_ParsesFixedPointFields()
    {
        const string orderId = "order-current";
        _server.Given(Request.Create()
                .WithPath($"/trade-api/v2/portfolio/orders/{orderId}")
                .UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "application/json")
                .WithBody("""
                {
                    "order": {
                        "order_id": "order-current",
                        "ticker": "MARKET-ABC",
                        "fill_count_fp": "1.50",
                        "remaining_count_fp": "8.50",
                        "initial_count_fp": "10.00",
                        "yes_price_dollars": "0.5600",
                        "subaccount_number": 2,
                        "exchange_index": 1,
                        "last_update_reason": "PostOnlyCrossCancel"
                    }
                }
                """));

        var result = await _client.GetOrderAsync(orderId);

        result.FillCountFp.Should().Be("1.50");
        result.RemainingCountFp.Should().Be("8.50");
        result.SubaccountNumber.Should().Be(2);
        result.ExchangeIndex.Should().Be(1);
        result.LastUpdateReason.Should().Be("PostOnlyCrossCancel");
    }

    [Fact]
    public async Task ListQueuePositionsAsync_AppliesFiltersAndParsesFixedPointPosition()
    {
        _server.Given(Request.Create()
                .WithPath("/trade-api/v2/portfolio/orders/queue_positions")
                .WithParam("event_ticker", "EVENT-1")
                .WithParam("subaccount", "0")
                .UsingGet())
            .RespondWith(Response.Create().WithStatusCode(200)
                .WithHeader("Content-Type", "application/json")
                .WithBody("""{"queue_positions":[{"order_id":"order-1","market_ticker":"MARKET-1","queue_position_fp":"3.50"}]}"""));

        var result = await _client.ListQueuePositionsAsync(new QueuePositionsQuery
        {
            EventTicker = "EVENT-1",
            Subaccount = 0,
            MarketTickers = ["MARKET-1"]
        });

        result.QueuePositions.Should().ContainSingle();
        result.QueuePositions[0].QueuePositionFp.Should().Be("3.50");
    }

    [Fact]
    public void QueuePositionsQuery_JoinsMarketTickersAsDocumented()
    {
        var query = new QueuePositionsQuery { MarketTickers = ["MARKET-A", "MARKET-B"] };

        query.ToQueryString().Should().Be("?market_tickers=MARKET-A%2CMARKET-B");
    }

    [Fact]
    public async Task GetQueuePositionAsync_UsesOrderIdPath()
    {
        _server.Given(Request.Create()
                .WithPath("/trade-api/v2/portfolio/orders/order-1/queue_position")
                .UsingGet())
            .RespondWith(Response.Create().WithStatusCode(200)
                .WithHeader("Content-Type", "application/json")
                .WithBody("""{"queue_position_fp":"7.25"}"""));

        var result = await _client.GetQueuePositionAsync("order-1");
        result.QueuePositionFp.Should().Be("7.25");
    }
}
