using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using KalshiSharp.Auth;
using KalshiSharp.Configuration;
using KalshiSharp.Serialization;
using KalshiSharp.Models.Enums;
using KalshiSharp.Models.WebSocket;
using KalshiSharp.WebSockets;
using KalshiSharp.WebSockets.Connections;
using KalshiSharp.WebSockets.ReconnectPolicy;
using KalshiSharp.WebSockets.Subscriptions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using Xunit;
using System.Globalization;

namespace KalshiSharp.Tests.WebSockets;

/// <summary>
/// WebSocket message replay tests to verify message parsing and dispatch.
/// </summary>
public sealed class WebSocketReplayTests : IAsyncDisposable
{
    // Test RSA private key for signing (not a real key - only used for unit tests)
    private const string TestRsaPrivateKey = """
        -----BEGIN PRIVATE KEY-----
        MIIEvQIBADANBgkqhkiG9w0BAQEFAASCBKcwggSjAgEAAoIBAQC9nETfOUf/rPoF
        D53iaRwJ9cOHf6ewQZ3t/M3NQPgF/MYFU7txHzBjo8AuS+BMkLfZpxssl1YTZ6wW
        jlCEzmNrc4yDXZX9JIF9wMHdla+zOVVKEtsI3Pp9rvDOQof8J3C1+HugVA3Uqlqf
        Ot6i5T74XBeu4jLpGRF+uLcLtVHEY/LFPZd5pyJTckKi52/eJCKM5mH8szIysxil
        ewH04nU0p2J9Wp0qMPbC2uCA+8pb++94QUmQIZb4LoCdeT8r66OKz2k+csNITGxo
        gCfj6uDJ119ckGXWqa+2zvbscVIf75pYqC06/8YB6J7I79Y3Z4NCTWHMJ36oqnoQ
        HdzRMJlrAgMBAAECggEAHmohMA9fqbcE+efZ4xYKLdzSyvrimqbD3wd0ua5ouokj
        +HnIcOpYWDtNmf+I0K9MFmk0NjBmWcGA/LNCXjM/Bl7oFLBf3VXMQbA4SMN4hg61
        zCZ/JQpRUfTMYsGQT5XCAiaEKiEhgNH8rFsEmGuecLdRAzf8g6CGSmX10rZ4kcBR
        ndIiRJ3INWlDtwSTB1/VVi7gVOwbpzkMvLWvAoeulPWVRDT9vzcJ14/ZHfMAexSj
        s804lsx/b/Btwh9X0RstXv9VDT13a8ADb0+VKCaxda944AxySGYriD4XaSwIviRJ
        IA9CnUrplj+VpV4V6bpxWB/1bC1wctr8lp+9szf4qQKBgQDwlI6prST/jDMo8nyr
        RHbMSYQICRpy88+BjNWCB31albpSow5Q5xJCo5m+mbIp7gHGM1xjAC0CJCYI66pU
        HyY6zjCaDhD6ZFtSidLfbiEQFfSsmH+Zh66DO3P3Zl/EEuA/l5JJRK02KnExcbqq
        uf4YQQQqfu4y15ClWqHOcrK8MwKBgQDJw2XVlkA+Y4OAfwlSjJQ/0o5tlYnnFu9H
        tvkCaYACmzhzOdxtFWeDu3e2h0bv/2RabMv0Z+ss/jbEm+a2JYAtU3B0ROkE+T07
        o1rmsYcAwIafP02VrbxcCxoiCUQfsiEKKkntJ13gVUn27i8pCO19NNsn+x/hvqGq
        4bld0YB16QKBgAb6eCzpzdHv0igU6JLbOIrycvb8tJyy/8jlOeg8qWEwSKhO/IJS
        QZBXSIVj1ewrcDe8k6h3f9a5D7VgiJ9KDATWqEg/sjRhJtj9EHXUrvbVfDRpdAIT
        EnfSCKobeRmp5oFRtzeS22df0cq6XszG+lzfvewxpF0rLZHuUBU59H9LAoGBAI0X
        A+5RTImUQ1AnBdjhD4Z18j11deLQqfEnZYgnSGoKK3aAPsFVV3bKMJPGk3eey4lk
        TVeTF+T1vEzOjI5ROQn5MElOKvjcZdJ/kECEYljHSRyxQsrpnC9tYA/vFOFpSit2
        mQ2rGr2WRsvTkc0LPi/xN1QFCy1shlcd0+dkaoWJAoGAH7JB8B4dkF4wiMw8REeU
        VGgsrK4Az4DpVrMwvRAgiclQ2BWRKKYomYFRQTaxZQiK6e6+U6Wx+uCtD6xfGqPL
        WSbtzPKf+c7URfAI+hggsvDmHlLtCNrv0uPPv3g0Qzw3l8hFgJBTT9bb3jgdAxc1
        +3EvzhRBF16l2qi0IEdPwM0=
        -----END PRIVATE KEY-----
        """;

    private readonly MockWebSocketConnection _mockConnection;
    private readonly KalshiWebSocketClient _client;

    public WebSocketReplayTests()
    {
        var options = Options.Create(new KalshiClientOptions
        {
            ApiKey = "test-api-key",
            ApiSecret = TestRsaPrivateKey,
            Environment = KalshiEnvironment.Demo
        });

        var clock = Substitute.For<ISystemClock>();
        clock.UtcNow.Returns(DateTimeOffset.UtcNow);

        _mockConnection = new MockWebSocketConnection();
        var reconnectPolicy = new ExponentialBackoffPolicy();

        _client = new KalshiWebSocketClient(
            options,
            _mockConnection,
            reconnectPolicy,
            clock,
            NullLogger<KalshiWebSocketClient>.Instance);
    }

    public async ValueTask DisposeAsync()
    {
        await _client.DisposeAsync();
    }

    [Fact]
    public async Task PythSubscription_SendsDocumentedCommands()
    {
        _mockConnection.SetupConnect();
        await _client.ConnectAsync();
        await _client.SubscribeAsync(new PythSubscription { UnderlyingTickers = ["Metal.XAU/USD", "InterestRate.US2Y"] });
        using (var initial = JsonDocument.Parse(_mockConnection.SentMessages[^1]))
        {
            initial.RootElement.GetProperty("params").GetProperty("channels")[0].GetString().Should().Be("pyth_value");
            initial.RootElement.GetProperty("params").GetProperty("underlying_tickers")[1].GetString().Should().Be("InterestRate.US2Y");
            initial.RootElement.GetProperty("params").TryGetProperty("market_tickers", out _).Should().BeFalse();
        }
        await _client.SubscribeAsync(new PythSubscription());
        using (var empty = JsonDocument.Parse(_mockConnection.SentMessages[^1]))
            empty.RootElement.GetProperty("params").TryGetProperty("underlying_tickers", out _).Should().BeFalse();

        var firstId = await _client.UpdatePythSubscriptionAsync(17, PythSubscriptionUpdateAction.SubscribeUnderlyings, ["all"]);
        using (var update = JsonDocument.Parse(_mockConnection.SentMessages[^1]))
        {
            var parameters = update.RootElement.GetProperty("params");
            update.RootElement.GetProperty("id").GetInt32().Should().Be(firstId);
            parameters.GetProperty("sid").GetInt32().Should().Be(17);
            parameters.GetProperty("action").GetString().Should().Be("subscribe_underlyings");
            parameters.GetProperty("underlying_tickers")[0].GetString().Should().Be("all");
        }
        await _client.UpdatePythSubscriptionAsync(17, PythSubscriptionUpdateAction.UnsubscribeUnderlyings, ["all"]);
        _mockConnection.SentMessages[^1].Should().Contain("unsubscribe_underlyings");
        var listId = await _client.UpdatePythSubscriptionAsync(17, PythSubscriptionUpdateAction.UnderlyingList);
        listId.Should().NotBe(firstId);
        using (var list = JsonDocument.Parse(_mockConnection.SentMessages[^1]))
            list.RootElement.GetProperty("id").GetInt32().Should().Be(listId);
        _mockConnection.SentMessages[^1].Should().Contain("underlying_list").And.NotContain("underlying_tickers");
        var invalid = () => _client.UpdatePythSubscriptionAsync(17, PythSubscriptionUpdateAction.SubscribeUnderlyings);
        await invalid.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public void State_Initially_IsDisconnected()
    {
        _client.State.Should().Be(ConnectionState.Disconnected);
    }

    [Fact]
    public async Task ConnectAsync_TransitionsToAuthenticated()
    {
        // Arrange
        _mockConnection.SetupConnect();

        // Act
        await _client.ConnectAsync();

        // Assert
        _client.State.Should().Be(ConnectionState.Authenticated);
    }

    [Fact]
    public async Task DisconnectAsync_TransitionsToDisconnected()
    {
        // Arrange
        _mockConnection.SetupConnect();
        await _client.ConnectAsync();

        // Act
        await _client.DisconnectAsync();

        // Assert
        _client.State.Should().Be(ConnectionState.Disconnected);
    }

    [Fact]
    public async Task SubscribeAsync_SendsSubscribeCommand()
    {
        // Arrange
        _mockConnection.SetupConnect();
        await _client.ConnectAsync();

        var subscription = new OrderBookSubscription
        {
            Markets = ["MARKET-ABC"]
        };

        // Act
        await _client.SubscribeAsync(subscription);

        // Assert
        var sentMessages = _mockConnection.SentMessages;
        sentMessages.Should().HaveCountGreaterOrEqualTo(1); // Subscribe (auth is now via headers)

        var subscribeMessage = sentMessages[^1];
        subscribeMessage.Should().Contain("\"cmd\":\"subscribe\"");
        subscribeMessage.Should().Contain("\"channels\":[\"orderbook_delta\"]");
        subscribeMessage.Should().Contain("\"market_tickers\":[\"MARKET-ABC\"]");
    }

    [Fact]
    public async Task SubscribeAsync_OrderBookOmittedConventionPreservesExistingWireShape()
    {
        _mockConnection.SetupConnect();
        await _client.ConnectAsync();
        await _client.SubscribeAsync(OrderBookSubscription.ForMarkets("MARKET-ABC"));
        _mockConnection.SentMessages[^1].Should().NotContain("use_yes_price");
    }

    [Theory]
    [InlineData(true, "true")]
    [InlineData(false, "false")]
    public async Task SubscribeAsync_OrderBookSendsExplicitPriceConvention(bool useYesPrice, string wireValue)
    {
        _mockConnection.SetupConnect();
        await _client.ConnectAsync();
        var subscription = OrderBookSubscription.ForMarkets("MARKET-ABC") with { UseYesPrice = useYesPrice };
        await _client.SubscribeAsync(subscription);
        _mockConnection.SentMessages[^1].Should().Contain($"\"use_yes_price\":{wireValue}");
        await _client.UnsubscribeAsync(subscription);
        _mockConnection.SentMessages[^1].Should().NotContain("use_yes_price");
    }

    [Fact]
    public async Task ReconnectAsync_ReplaysExplicitOrderBookPriceConvention()
    {
        _mockConnection.SetupConnect();
        await _client.ConnectAsync();
        await _client.SubscribeAsync(OrderBookSubscription.ForMarkets("MARKET-ABC") with { UseYesPrice = true });
        var deadline = DateTimeOffset.UtcNow + TimeSpan.FromSeconds(5);
        while (_mockConnection.SentMessages.Count < 2 && DateTimeOffset.UtcNow < deadline)
            await Task.Delay(TimeSpan.FromMilliseconds(10));
        var messages = _mockConnection.SentMessages;
        messages.Should().HaveCountGreaterOrEqualTo(2);
        messages[0].Should().Contain("\"use_yes_price\":true");
        messages[1].Should().Contain("\"use_yes_price\":true");
        messages[1].Should().Contain("\"market_tickers\":[\"MARKET-ABC\"]");
    }

    [Fact]
    public async Task SubscribeAsync_OtherChannelDoesNotSendOrderBookConvention()
    {
        _mockConnection.SetupConnect();
        await _client.ConnectAsync();
        await _client.SubscribeAsync(TickerSubscription.ForMarkets("MARKET-ABC"));
        _mockConnection.SentMessages[^1].Should().NotContain("use_yes_price");
    }

    [Fact]
    public async Task UnsubscribeAsync_SendsUnsubscribeCommand()
    {
        // Arrange
        _mockConnection.SetupConnect();
        await _client.ConnectAsync();

        var subscription = new TradeSubscription
        {
            Markets = ["MARKET-XYZ"]
        };

        await _client.SubscribeAsync(subscription);

        // Act
        await _client.UnsubscribeAsync(subscription);

        // Assert
        var lastMessage = _mockConnection.SentMessages[^1];
        lastMessage.Should().Contain("\"cmd\":\"unsubscribe\"");
        lastMessage.Should().Contain("\"channels\":[\"trade\"]");
    }

    [Fact]
    public async Task UnsubscribeAsync_BySubscriptionId_SendsServerAssignedId()
    {
        _mockConnection.SetupConnect();
        await _client.ConnectAsync();

        await _client.UnsubscribeAsync(42);

        var lastMessage = _mockConnection.SentMessages[^1];
        lastMessage.Should().Contain("\"cmd\":\"unsubscribe\"");
        lastMessage.Should().Contain("\"sids\":[42]");
        lastMessage.Should().NotContain("\"channels\"");
    }

    [Fact]
    public async Task SubscribeAsync_TickerCanSkipInitialAcknowledgement()
    {
        _mockConnection.SetupConnect();
        await _client.ConnectAsync();

        await _client.SubscribeAsync(new TickerSubscription
        {
            Markets = ["MARKET-XYZ"],
            SkipTickerAck = true
        });

        _mockConnection.SentMessages[^1].Should().Contain("\"skip_ticker_ack\":true");
    }

    [Fact]
    public async Task UpdateSubscriptionAsync_SendsSnapshotRefreshCommand()
    {
        _mockConnection.SetupConnect();
        await _client.ConnectAsync();

        await _client.UpdateSubscriptionAsync(17, SubscriptionUpdateAction.GetSnapshot, ["MARKET-1"]);

        var command = _mockConnection.SentMessages[^1];
        command.Should().Contain("\"cmd\":\"update_subscription\"");
        command.Should().Contain("\"sids\":[17]");
        command.Should().Contain("\"action\":\"get_snapshot\"");
        command.Should().Contain("\"market_tickers\":[\"MARKET-1\"]");
    }

    [Fact]
    public async Task SubscribeAsync_LifecycleChannel_DoesNotAddMarketFilter()
    {
        _mockConnection.SetupConnect();
        await _client.ConnectAsync();

        await _client.SubscribeAsync(new MarketLifecycleSubscription());

        var command = _mockConnection.SentMessages[^1];
        command.Should().Contain("\"channels\":[\"market_lifecycle_v2\"]");
        command.Should().NotContain("market_tickers");
    }

    [Fact]
    public async Task SubscribeAsync_CoverLifecycleDoesNotSendMarketFilters()
    {
        _mockConnection.SetupConnect();
        await _client.ConnectAsync();
        await _client.SubscribeAsync(new CoverMarketLifecycleSubscription { Markets = ["ignored"] });
        var command = _mockConnection.SentMessages[^1];
        command.Should().Contain("\"channels\":[\"cover_market_lifecycle\"]");
        command.Should().NotContain("market_tickers");
    }

    [Fact]
    public async Task SubscribeAsync_CommunicationsUsesDocumentedFiltersWithoutMarketTickers()
    {
        _mockConnection.SetupConnect();
        await _client.ConnectAsync();

        await _client.SubscribeAsync(new CommunicationsSubscription
        {
            SelfOnly = true,
            ShardFactor = 10,
            ShardKey = 3
        });

        var command = _mockConnection.SentMessages[^1];
        command.Should().Contain("\"channels\":[\"communications\"]");
        command.Should().Contain("\"user_filter\":\"self\"");
        command.Should().Contain("\"shard_factor\":10");
        command.Should().Contain("\"shard_key\":3");
        command.Should().NotContain("market_tickers");
    }

    [Fact]
    public async Task SubscribeAsync_CommunicationsRejectsIncompleteSharding()
    {
        _mockConnection.SetupConnect();
        await _client.ConnectAsync();

        var operation = () => _client.SubscribeAsync(new CommunicationsSubscription { ShardFactor = 2 });

        await operation.Should().ThrowAsync<ArgumentException>();
    }

    [Theory]
    [InlineData("rfq_created", typeof(RfqCreatedUpdate))]
    [InlineData("rfq_deleted", typeof(RfqDeletedUpdate))]
    [InlineData("quote_created", typeof(QuoteCreatedUpdate))]
    [InlineData("quote_accepted", typeof(QuoteAcceptedUpdate))]
    [InlineData("quote_executed", typeof(QuoteExecutedUpdate))]
    public void CommunicationsMessages_DeserializeDocumentedEnvelopes(string type, Type expectedType)
    {
        var message = type.StartsWith("rfq_", StringComparison.Ordinal)
            ? "{\"id\":\"rfq-1\",\"creator_id\":\"creator\",\"market_ticker\":\"MARKET\"}"
            : type == "quote_executed"
                ? "{\"quote_id\":\"quote-1\",\"rfq_id\":\"rfq-1\",\"quote_creator_id\":\"quote-creator\",\"rfq_creator_id\":\"rfq-creator\",\"market_ticker\":\"MARKET\",\"client_order_id\":\"client-1\"}"
                : "{\"quote_id\":\"quote-1\",\"rfq_id\":\"rfq-1\",\"quote_creator_id\":\"quote-creator\",\"rfq_creator_id\":\"rfq-creator\",\"market_ticker\":\"MARKET\"}";
        var json = $"{{\"type\":\"{type}\",\"sid\":15,\"sending_ts_ms\":1669149841234,\"msg\":{message}}}";

        var result = JsonSerializer.Deserialize<WebSocketMessage>(json, KalshiJsonOptions.Default);

        result.Should().BeOfType(expectedType);
        result!.SendingTimestampUtc.Should().Be(DateTimeOffset.FromUnixTimeMilliseconds(1669149841234));
    }

    [Theory]
    [InlineData(",\"allowed_leg_misses\":0", 0)]
    [InlineData(",\"allowed_leg_misses\":2", 2)]
    [InlineData("", null)]
    public void RfqCreatedMessage_PreservesAllowedLegMisses(string field, int? expected)
    {
        var json = "{\"type\":\"rfq_created\",\"msg\":{\"id\":\"rfq-1\",\"creator_id\":\"creator\",\"market_ticker\":\"MARKET\"" + field + "}}";
        var update = JsonSerializer.Deserialize<WebSocketMessage>(json, KalshiJsonOptions.Default)
            .Should().BeOfType<RfqCreatedUpdate>().Subject;

        update.Message.AllowedLegMisses.Should().Be(expected);
    }

    [Fact]
    public void QuoteAcceptedMessage_DeserializesDocumentedPayloadFields()
    {
        const string json = """
        {"type":"quote_accepted","msg":{"quote_id":"quote-1","rfq_id":"rfq-1","quote_creator_id":"quote-creator","rfq_creator_id":"rfq-creator","market_ticker":"MARKET","yes_bid_dollars":"0.3500","no_bid_dollars":"0.6500","accepted_side":"yes","contracts_accepted_fp":"50.00","yes_contracts_offered_fp":"100.00","no_contracts_offered_fp":"200.00","rfq_target_cost_dollars":"0.3500","subaccount":3}}
        """;

        var update = JsonSerializer.Deserialize<WebSocketMessage>(json, KalshiJsonOptions.Default)
            .Should().BeOfType<QuoteAcceptedUpdate>().Subject;

        update.Message.AcceptedSide.Should().Be(OrderSide.Yes);
        update.Message.ContractsAcceptedFp.Should().Be("50.00");
        update.Message.YesContractsOfferedFp.Should().Be("100.00");
        update.Message.RfqTargetCostDollars.Should().Be("0.3500");
        update.Message.Subaccount.Should().Be(3);
    }

    [Theory]
    [InlineData("market_lifecycle_v2", typeof(MarketLifecycleUpdate))]
    [InlineData("multivariate_market_lifecycle", typeof(MultivariateMarketLifecycleUpdate))]
    public void LifecycleMarketMessages_DeserializeCurrentSchema(string type, Type expectedType)
    {
        var json = """
        {
          "type":"MESSAGE_TYPE",
          "sid":3,
          "msg":{
            "market_ticker":"MARKET-1",
            "event_type":"price_level_structure_updated",
            "exchange_index":1,
            "settlement_value":"1.0000",
            "price_level_structure":"custom",
            "price_ranges":[{"start":"0.0000","end":"1.0000","step":"0.0010"}],
            "additional_metadata":{"event_ticker":"EVENT-1","strike_type":"greater","custom_strike":{"value":"10.5"}}
          }
        }
        """.Replace("MESSAGE_TYPE", type, StringComparison.Ordinal);

        var result = JsonSerializer.Deserialize<WebSocketMessage>(json, KalshiJsonOptions.Default);

        result.Should().BeOfType(expectedType);
        var body = result switch
        {
            MarketLifecycleUpdate standard => standard.Message,
            MultivariateMarketLifecycleUpdate multivariate => multivariate.Message,
            _ => throw new InvalidOperationException()
        };
        body.ExchangeIndex.Should().Be(1);
        body.PriceRanges.Should().ContainSingle();
        body.AdditionalMetadata!.CustomStrike.Should().NotBeNull();
    }

    [Fact]
    public void EventLifecycleAndFeeMessages_Deserialize()
    {
        const string eventJson = """{"type":"event_lifecycle","msg":{"event_ticker":"EVENT-1","exchange_index":2,"title":"Event","series_ticker":"SERIES"}}""";
        const string feeJson = """{"type":"event_fee_update","msg":{"event_ticker":"EVENT-1","fee_type_override":"quadratic","fee_multiplier_override":1.25}}""";

        var lifecycle = JsonSerializer.Deserialize<WebSocketMessage>(eventJson, KalshiJsonOptions.Default);
        var fee = JsonSerializer.Deserialize<WebSocketMessage>(feeJson, KalshiJsonOptions.Default);

        lifecycle.Should().BeOfType<EventLifecycleUpdate>().Which.Message.ExchangeIndex.Should().Be(2);
        fee.Should().BeOfType<EventFeeUpdate>().Which.Message.FeeMultiplierOverride.Should().Be(1.25m);
    }

    [Fact]
    public void MilestoneUpdated_DeserializesDocumentedPayload()
    {
        const string json = """
        {"type":"milestone_updated","sid":5,"seq":11,"msg":{
          "milestone_id":"milestone-1","last_updated_ts_us":1796140552100001,
          "milestone":{"id":"milestone-1","category":"Sports","type":"football_game",
            "start_date":"2026-12-05T18:00:00Z","related_event_tickers":["EVENT-1"],
            "primary_event_tickers":["EVENT-1"],"title":"Game","notification_message":"Starts soon",
            "details":{"home_team_id":"team-1"},"source_ids":{},
            "last_updated_ts":"2026-12-01T15:55:52.100001Z"}}}
        """;

        var result = JsonSerializer.Deserialize<WebSocketMessage>(json, KalshiJsonOptions.Default);

        var update = result.Should().BeOfType<MilestoneUpdated>().Subject;
        update.Sid.Should().Be(5);
        update.Message.MilestoneId.Should().Be("milestone-1");
        update.Message.LastUpdatedTsUs.Should().Be(1796140552100001L);
        update.Message.Milestone.Id.Should().Be("milestone-1");
        update.Message.Milestone.Details.GetProperty("home_team_id").GetString().Should().Be("team-1");
    }

    [Fact]
    public void EventFinalized_DeserializesDocumentedEnvelope()
    {
        const string json = """{"type":"event_finalized","sid":5,"msg":{"event_ticker":"EVENT-1","finalized_ts":1669149841}}""";

        var result = JsonSerializer.Deserialize<WebSocketMessage>(json, KalshiJsonOptions.Default);

        var finalized = result.Should().BeOfType<EventFinalizedNotification>().Subject;
        finalized.Type.Should().Be("event_finalized");
        finalized.Sid.Should().Be(5);
        finalized.Message.EventTicker.Should().Be("EVENT-1");
        finalized.Message.FinalizedTs.Should().Be(1669149841);
    }

    [Fact]
    public void MarketLifecycleEventFinalized_Deserializes()
    {
        const string json = """{"type":"market_lifecycle_v2","sid":3,"msg":{"event_type":"event_finalized","event_ticker":"EVENT-1","finalized_ts":1796947200}}""";

        var result = JsonSerializer.Deserialize<WebSocketMessage>(json, KalshiJsonOptions.Default);

        var finalized = result.Should().BeOfType<EventFinalizedUpdate>().Subject;
        finalized.Sid.Should().Be(3);
        finalized.Type.Should().Be("market_lifecycle_v2");
        finalized.Message.EventTicker.Should().Be("EVENT-1");
        finalized.Message.FinalizedTs.Should().Be(1796947200);
    }

    [Fact]
    public void OrderGroupUpdate_DeserializesCurrentSchema()
    {
        const string json = """
        {
          "type": "order_group_update",
          "sid": 5,
          "sending_ts_ms": 1704067200123,
          "msg": {
            "order_group_id": "og-1",
            "status": "triggered",
            "triggered": true,
            "exchange_index": 1,
            "subaccount": 2,
            "contracts_limit": 100,
            "contracts_limit_fp": "100.00",
            "order_ids": ["order-1"]
          }
        }
        """;

        var result = JsonSerializer.Deserialize<WebSocketMessage>(json, KalshiJsonOptions.Default);

        var update = result.Should().BeOfType<OrderGroupUpdate>().Subject;
        update.Message.OrderGroupId.Should().Be("og-1");
        update.Message.ExchangeIndex.Should().Be(1);
        update.Message.ContractsLimitFp.Should().Be("100.00");
        update.Message.Triggered.Should().BeTrue();
        update.SendingTimestampUtc.Should().Be(DateTimeOffset.FromUnixTimeMilliseconds(1704067200123));
    }

    [Fact]
    public async Task Messages_ReceivesOrderBookUpdate()
    {
        // Arrange
        _mockConnection.SetupConnect();
        await _client.ConnectAsync();

        var updateJson = """
            {
                "type": "orderbook_delta",
                "seq": 12345,
                "msg" : {
                  "ts": 1704067200000,
                  "market_ticker": "MARKET-ABC",
                  "market_id": "6F31765E-D070-41B9-A6EA-6AF3274B362B",
                  "price": 50,
                  "delta": 100,
                  "side": "yes"
                }
            }
            """;

        _mockConnection.EnqueueMessage(updateJson);

        // Act
        var messages = new List<WebSocketMessage>();
        var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(500));

        try
        {
            await foreach (var msg in _client.Messages.WithCancellation(cts.Token))
            {
                messages.Add(msg);
                if (messages.Count >= 1)
                {
                    break;
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Expected
        }

        // Assert
        messages.Should().HaveCount(1);
        var update = messages[0].Should().BeOfType<OrderBookUpdate>().Subject;
        update.Message.MarketTicker.Should().Be("MARKET-ABC");
        update.Message.Price.Should().Be(50);
        update.Message.Delta!.Should().Be(100);
        update.Message.Side!.Should().Be("yes");
        update.Message.IsYesSide!.Should().BeTrue();
        update.Sequence.Should().Be(12345);
    }

    [Fact]
    public async Task Messages_ReceivesOrderBookSnapshot()
    {
        // Arrange
        _mockConnection.SetupConnect();
        await _client.ConnectAsync();

        var snapshotJson = """
            {                
                "type": "orderbook_snapshot",
                "msg": {
                 "market_id": "6F31765E-D070-41B9-A6EA-6AF3274B362B",
                 "market_ticker": "MARKET-ABC",
                 "yes": [[50, 100], [51, 200]],
                 "no": [[49, 150]]
                }
            }
            """;

        _mockConnection.EnqueueMessage(snapshotJson);

        // Act
        var messages = new List<WebSocketMessage>();
        var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(500));

        try
        {
            await foreach (var msg in _client.Messages.WithCancellation(cts.Token))
            {
                messages.Add(msg);
                if (messages.Count >= 1)
                {
                    break;
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Expected
        }

        // Assert
        var snapshot = messages[0].Should().BeOfType<OrderBookSnapshot>().Subject;
        snapshot.Message.MarketTicker.Should().Be("MARKET-ABC");
        snapshot.Message.Yes!.Should().HaveCount(2);
        snapshot.Message.No!.Should().HaveCount(1);
    }

    [Fact]
    public async Task Messages_ReceivesTradeUpdate()
    {
        // Arrange
        _mockConnection.SetupConnect();
        await _client.ConnectAsync();

        var tradeJson = """
            {
                "type": "trade",
                "seq": 999,
                "msg": {
                    "ts": 1704067200,
                    "market_ticker": "MARKET-XYZ",
                    "market_id": "6F31765E-D070-41B9-A6EA-6AF3274B362B",
                    "trade_id": "trade-123",
                    "side": "yes",
                    "count": 50,
                    "yes_price": 65,
                    "no_price": 35,
                    "taker_side": "yes"
                }
            }
            """;

        _mockConnection.EnqueueMessage(tradeJson);

        // Act
        var messages = new List<WebSocketMessage>();
        var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(500));

        try
        {
            await foreach (var msg in _client.Messages.WithCancellation(cts.Token))
            {
                messages.Add(msg);
                if (messages.Count >= 1)
                {
                    break;
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Expected
        }

        // Assert
        var trade = messages[0].Should().BeOfType<TradeUpdate>().Subject;
        trade.Message.MarketTicker!.Should().Be("MARKET-XYZ");
        trade.Message.TradeId!.Should().Be("trade-123");
        trade.Message.Count!.Should().Be(50);
        trade.Message.YesPrice!.Should().Be(65);
    }

    [Fact]
    public void CurrentTradePayload_UsesMillisecondTimestampAndFixedPointFields()
    {
        const string json = """
            {
              "type": "trade",
              "seq": 1000,
              "msg": {
                "trade_id": "trade-current",
                "market_ticker": "KXTEST-26AUG19",
                "yes_price_dollars": "0.4325",
                "no_price_dollars": "0.5675",
                "count_fp": "10.50",
                "is_block_trade": true,
                "taker_outcome_side": "yes",
                "taker_book_side": "bid",
                "ts": 1787155200,
                "ts_ms": 1787155200123
              }
            }
            """;

        var message = JsonSerializer.Deserialize<WebSocketMessage>(json, KalshiJsonOptions.Default);

        var trade = message.Should().BeOfType<TradeUpdate>().Subject;
        trade.Message.YesPriceDollars.Should().Be("0.4325");
        trade.Message.CountFp.Should().Be("10.50");
        trade.Message.IsBlockTrade.Should().BeTrue();
        trade.Message.TakerOutcomeSide.Should().Be(OrderSide.Yes);
        trade.Message.TakerBookSide.Should().Be(OrderBookSide.Bid);
        trade.Message.TimeStamp.Should().Be(DateTimeOffset.FromUnixTimeMilliseconds(1787155200123));
    }

    [Fact]
    public void CurrentOrderBookDelta_DeserializesWithoutRemovedIntegerFields()
    {
        const string json = """
            {
              "type": "orderbook_delta",
              "seq": 3,
              "sending_ts_ms": 1787155200999,
              "msg": {
                "market_ticker": "KXTEST-26AUG19",
                "market_id": "9b0f6b43-5b68-4f9f-9f02-9a2d1b8ac1a1",
                "price_dollars": "0.4325",
                "delta_fp": "-54.00",
                "side": "yes",
                "last_update_reason": "PostOnlyCrossCancel",
                "ts_ms": 1787155200123
              }
            }
            """;

        var update = JsonSerializer.Deserialize<WebSocketMessage>(json, KalshiJsonOptions.Default)
            .Should().BeOfType<OrderBookUpdate>().Subject;

        update.Message.PriceDollars.Should().Be("0.4325");
        update.Message.DeltaFp.Should().Be("-54.00");
        update.Message.LastUpdateReason.Should().Be("PostOnlyCrossCancel");
        update.Message.TsMs.Should().Be(1787155200123);
        update.SendingTsMs.Should().Be(1787155200999);
        update.SendingTimestampUtc.Should().Be(DateTimeOffset.FromUnixTimeMilliseconds(1787155200999));
    }

    [Fact]
    public void CurrentPrivateChannelPayloads_DeserializeWithoutLegacyFields()
    {
        const string orderJson = """
            {
              "type": "user_order",
              "sending_ts_ms": 1787155200999,
              "msg": {
                "order_id": "order-current",
                "last_update_reason": "PostOnlyCrossCancel",
                "ticker": "KXTEST-26AUG19",
                "exchange_index": 2,
                "is_yes": true,
                "outcome_side": "yes",
                "book_side": "bid",
                "yes_price_dollars": "0.4325",
                "taker_fill_cost_dollars": "2.5950",
                "maker_fill_cost_dollars": "0.0000",
                "initial_count_fp": "10.00",
                "remaining_count_fp": "4.00",
                "fill_count_fp": "6.00",
                "created_ts_ms": 1787155200123,
                "last_updated_ts_ms": 1787155200456
              }
            }
            """;
        const string fillJson = """
            {
              "type": "fill",
              "msg": {
                "trade_id": "trade-current",
                "order_id": "order-current",
                "market_ticker": "KXTEST-26AUG19",
                "exchange_index": 1,
                "is_taker": true,
                "outcome_side": "yes",
                "book_side": "bid",
                "yes_price_dollars": "0.4325",
                "count_fp": "6.00",
                "ts_ms": 1787155200456
              }
            }
            """;
        const string positionJson = """
            {
              "type": "market_position",
              "msg": {
                "user_id": "user-current",
                "market_ticker": "KXTEST-26AUG19",
                "position_fp": "6.00",
                "position_cost_dollars": "2.5950",
                "ts_ms": 1787155200456
              }
            }
            """;

        var order = JsonSerializer.Deserialize<WebSocketMessage>(orderJson, KalshiJsonOptions.Default)
            .Should().BeOfType<UserOrderUpdate>().Subject;
        var fill = JsonSerializer.Deserialize<WebSocketMessage>(fillJson, KalshiJsonOptions.Default)
            .Should().BeOfType<FillUpdate>().Subject;
        var position = JsonSerializer.Deserialize<WebSocketMessage>(positionJson, KalshiJsonOptions.Default)
            .Should().BeOfType<MarketPositionUpdate>().Subject;

        order.Message.LastUpdateReason.Should().Be("PostOnlyCrossCancel");
        order.Message.RemainingCountFp.Should().Be("4.00");
        order.Message.ExchangeIndex.Should().Be(2);
        order.Message.IsYes.Should().BeTrue();
        order.Message.TakerFillCostDollars.Should().Be("2.5950");
        order.Message.LastUpdatedTsMs.Should().Be(1787155200456);
        order.SendingTsMs.Should().Be(1787155200999);
        fill.Message.CountFp.Should().Be("6.00");
        fill.Message.OutcomeSide.Should().Be(OrderSide.Yes);
        fill.Message.ExchangeIndex.Should().Be(1);
        position.Message.PositionFp.Should().Be("6.00");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("FutureReason")]
    public void UserOrderUpdate_AcceptsOptionalAndUnknownUpdateReason(string? reason)
    {
        var json = reason is null
            ? """{"type":"user_order","msg":{"order_id":"o","ticker":"t"}}"""
            : """{"type":"user_order","msg":{"order_id":"o","ticker":"t","last_update_reason":"REASON"}}""".Replace("REASON", reason);

        var update = JsonSerializer.Deserialize<WebSocketMessage>(json, KalshiJsonOptions.Default)
            .Should().BeOfType<UserOrderUpdate>().Subject;
        update.Message.LastUpdateReason.Should().Be(reason);
    }

    [Fact]
    public async Task Messages_ReceivesSubscriptionConfirmation()
    {
        // Arrange
        _mockConnection.SetupConnect();
        await _client.ConnectAsync();

        var confirmJson = """
            {
                "type": "subscribed",
                "msg": {
                  "channel": "orderbook_delta",
                  "sid": 42
                }
            }
            """;

        _mockConnection.EnqueueMessage(confirmJson);

        // Act
        var messages = new List<WebSocketMessage>();
        var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(500));

        try
        {
            await foreach (var msg in _client.Messages.WithCancellation(cts.Token))
            {
                messages.Add(msg);
                if (messages.Count >= 1)
                {
                    break;
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Expected
        }

        // Assert
        var confirm = messages[0].Should().BeOfType<SubscriptionConfirmation>().Subject;
        confirm.Message.Channel!.Should().Be("orderbook_delta");
        confirm.Message.Sid.Should().Be(42);
    }

    [Fact]
    public async Task Messages_ReceivesErrorMessage()
    {
        // Arrange
        _mockConnection.SetupConnect();
        await _client.ConnectAsync();

        var errorJson = """
            {
                "type": "error",                
                "msg": {
                    "code": 100,
                    "msg": "Market not found"
                }
            }
            """;

        _mockConnection.EnqueueMessage(errorJson);

        // Act
        var messages = new List<WebSocketMessage>();
        var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(500));

        try
        {
            await foreach (var msg in _client.Messages.WithCancellation(cts.Token))
            {
                messages.Add(msg);
                if (messages.Count >= 1)
                {
                    break;
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Expected
        }

        // Assert
        var error = messages[0].Should().BeOfType<ErrorMessageV2>().Subject;
        error.Message.Code.Should().Be(100);
        error.Message.ErrorMessage.Should().Be("Market not found");
    }

    [Fact]
    public void DeserializeError_SupportsPublishedFlatEnvelope()
    {
        const string json = """
            {
              "type": "error",
              "code": "invalid_request",
              "msg": "Ticker is required"
            }
            """;

        var error = JsonSerializer.Deserialize<WebSocketMessage>(json, KalshiJsonOptions.Default)
            .Should().BeOfType<ErrorMessage>().Subject;

        error.Code.Should().Be("invalid_request");
        error.Message.Should().Be("Ticker is required");
    }

    [Fact]
    public async Task Messages_UnknownType_PassesThrough()
    {
        // Arrange
        _mockConnection.SetupConnect();
        await _client.ConnectAsync();

        var unknownJson = """
            {
                "type": "future_feature",
                "sid": 12,
                "seq": 34,
                "sending_ts_ms": 1787155200999,
                "data": {"foo": "bar"}
            }
            """;

        _mockConnection.EnqueueMessage(unknownJson);

        // Act
        var messages = new List<WebSocketMessage>();
        var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(500));

        try
        {
            await foreach (var msg in _client.Messages.WithCancellation(cts.Token))
            {
                messages.Add(msg);
                if (messages.Count >= 1)
                {
                    break;
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Expected
        }

        // Assert
        var unknown = messages[0].Should().BeOfType<UnknownMessage>().Subject;
        unknown.RawType.Should().Be("future_feature");
        unknown.RawPayload.Should().NotBeNull();
        unknown.Sid.Should().Be(12);
        unknown.Sequence.Should().Be(34);
        unknown.SendingTsMs.Should().Be(1787155200999);
        unknown.RawPayload!.Value.GetProperty("sending_ts_ms").GetInt64().Should().Be(1787155200999);
    }

    [Fact]
    public async Task Messages_ReceivesOkMessage()
    {
        // Arrange
        _mockConnection.SetupConnect();
        await _client.ConnectAsync();

        var okJson = """
            {
                "type": "ok",
                "id": 123,
                "seq": 999,
                "market_tickers": ["MARKET-ABC", "MARKET-XYZ"],
                "market_ids": ["6F31765E-D070-41B9-A6EA-6AF3274B362B", "7A42876F-E181-52CA-B7FB-7BG4385C473C"]
            }
            """;

        _mockConnection.EnqueueMessage(okJson);

        // Act
        var messages = new List<WebSocketMessage>();
        var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(500));

        try
        {
            await foreach (var msg in _client.Messages.WithCancellation(cts.Token))
            {
                messages.Add(msg);
                if (messages.Count >= 1)
                {
                    break;
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Expected
        }

        // Assert
        var okMessage = messages[0].Should().BeOfType<OKMessage>().Subject;
        okMessage.Id.Should().Be(123);
        okMessage.Seq.Should().Be(999);
        okMessage.MarketTickers.Should().NotBeNull();
        okMessage.MarketTickers!.Should().HaveCount(2);
        okMessage.MarketTickers![0].Should().Be("MARKET-ABC");
        okMessage.MarketTickers![1].Should().Be("MARKET-XYZ");
        okMessage.MarketIds.Should().NotBeNull();
        okMessage.MarketIds!.Should().HaveCount(2);
    }

    [Fact]
    public async Task Messages_ReceivesTickerUpdate()
    {
        // Arrange
        _mockConnection.SetupConnect();
        await _client.ConnectAsync();

        var tickerJson = """
            {
                "type": "ticker",
                "seq": 1234,
                "msg": {
                    "market_ticker": "MARKET-ABC",
                    "market_id": "6F31765E-D070-41B9-A6EA-6AF3274B362B",
                    "price": 55,
                    "yes_bid": 54,
                    "yes_ask": 56,
                    "price_dollars": "0.55",
                    "yes_bid_dollars": "0.54",
                    "yes_ask_dollars": "0.56",
                    "yes_bid_size_fp": "12.50",
                    "yes_ask_size_fp": "8.25",
                    "last_trade_size_fp": "2.00",
                    "volume": 10000,
                    "volume_fp": 10000.00,
                    "open_interest": 5000,
                    "open_interest_fp": 5000.00,
                    "ts": 1771526292,
                    "time": "2026-02-19T18:38:12.398904Z",
                    "dollar_volume": 5500,
                    "dollar_open_interest": 2750
                }
            }
            """;

        _mockConnection.EnqueueMessage(tickerJson);

        // Act
        var messages = new List<WebSocketMessage>();
        var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(500));

        try
        {
            await foreach (var msg in _client.Messages.WithCancellation(cts.Token))
            {
                messages.Add(msg);
                if (messages.Count >= 1)
                {
                    break;
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Expected
        }

        // Assert
        var tickerUpdate = messages[0].Should().BeOfType<TickerUpdate>().Subject;
        tickerUpdate.Message.MarketTicker.Should().Be("MARKET-ABC");
        tickerUpdate.Message.MarketId.Should().Be(Guid.Parse("6F31765E-D070-41B9-A6EA-6AF3274B362B"));
        tickerUpdate.Message.Price.Should().Be(55);
        tickerUpdate.Message.YesBid.Should().Be(54);
        tickerUpdate.Message.YesAsk.Should().Be(56);
        tickerUpdate.Message.YesBidSizeFp.Should().Be("12.50");
        tickerUpdate.Message.YesAskSizeFp.Should().Be("8.25");
        tickerUpdate.Message.LastTradeSizeFp.Should().Be("2.00");
        tickerUpdate.Message.Volume.Should().Be(10000);
        tickerUpdate.Message.OpenInterest.Should().Be(5000);
        tickerUpdate.Message.TimeStamp.Should().Be(1771526292);
        tickerUpdate.Message.Time.Should().Be(DateTimeOffset.Parse("2026-02-19T18:38:12.398904Z", CultureInfo.InvariantCulture));
        tickerUpdate.Message.NoBid.Should().Be(44);
        tickerUpdate.Message.NoAsk.Should().Be(46);
    }

    [Fact]
    public async Task StateChanged_EventRaised_OnStateChange()
    {
        // Arrange
        var stateChanges = new List<(ConnectionState Previous, ConnectionState New)>();
        _client.StateChanged += (_, e) => stateChanges.Add((e.PreviousState, e.NewState));

        _mockConnection.SetupConnect();

        // Act
        await _client.ConnectAsync();

        // Assert
        stateChanges.Should().Contain((ConnectionState.Disconnected, ConnectionState.Connecting));
        stateChanges.Should().Contain((ConnectionState.Connecting, ConnectionState.Connected));
        stateChanges.Should().Contain((ConnectionState.Connected, ConnectionState.Authenticated));
    }

    [Fact]
    public async Task SubscribeAsync_WhenNotConnected_ThrowsInvalidOperationException()
    {
        // Arrange
        var subscription = new OrderBookSubscription { Markets = ["MARKET-ABC"] };

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _client.SubscribeAsync(subscription));
    }

    [Fact]
    public async Task ConnectAsync_WhenAlreadyConnected_ThrowsInvalidOperationException()
    {
        // Arrange
        _mockConnection.SetupConnect();
        await _client.ConnectAsync();

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _client.ConnectAsync());
    }

    [Fact]
    public void MessageParsing_OrderUpdate_ParsesCorrectly()
    {
        // Arrange
        var json = """
            {
                "type": "order",
                "seq": 100,
                "ts": 1704067200000,
                "order_id": "order-456",
                "market_ticker": "MARKET-ABC",
                "side": "yes",
                "order_type": "limit",
                "action": "place",
                "status": "resting",
                "count": 50,
                "remaining_count": 25,
                "yes_price": 55,
                "no_price": 45
            }
            """;

        // Act
        var message = JsonSerializer.Deserialize<WebSocketMessage>(json, KalshiJsonOptions.Default);

        // Assert
        var orderUpdate = message.Should().BeOfType<OrderUpdate>().Subject;
        orderUpdate.OrderId.Should().Be("order-456");
        orderUpdate.MarketTicker.Should().Be("MARKET-ABC");
        orderUpdate.Side.Should().Be(OrderSide.Yes);
        orderUpdate.Action.Should().Be("place");
        orderUpdate.Status.Should().Be(OrderStatus.Resting);
        orderUpdate.RemainingCount.Should().Be(25);
        orderUpdate.YesPrice.Should().Be(55);
        orderUpdate.FilledCount.Should().Be(25);
    }

    /// <summary>
    /// Mock WebSocket connection for testing.
    /// </summary>
    private sealed class MockWebSocketConnection : IWebSocketConnection
    {
        private readonly Queue<string> _messageQueue = new();
        private readonly List<string> _sentMessages = [];
        private readonly object _lock = new();
        private readonly SemaphoreSlim _messageAvailable = new(0);
        private ConnectionState _state = ConnectionState.Disconnected;
        private bool _connected;

        public ConnectionState State
        {
            get
            {
                lock (_lock)
                {
                    return _state;
                }
            }
        }

        public WebSocketState WebSocketState => _connected ? WebSocketState.Open : WebSocketState.None;

        public event EventHandler<ConnectionStateChangedEventArgs>? StateChanged;

        public IReadOnlyList<string> SentMessages { get { lock (_lock) return _sentMessages.ToArray(); } }

        public void SetupConnect()
        {
            // Allows connect to succeed by clearing any previous state.
            // State transitions happen during ConnectAsync.
            _connected = false;
        }

        public void EnqueueMessage(string json)
        {
            lock (_lock)
            {
                _messageQueue.Enqueue(json);
            }

            _messageAvailable.Release();
        }

        public Task ConnectAsync(Uri uri, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default)
        {
            TransitionState(ConnectionState.Connecting);
            _connected = true;
            TransitionState(ConnectionState.Connected);
            return Task.CompletedTask;
        }

        public Task SendAsync(ReadOnlyMemory<byte> message, CancellationToken cancellationToken = default)
        {
            var json = Encoding.UTF8.GetString(message.Span);
            lock (_lock) _sentMessages.Add(json);
            return Task.CompletedTask;
        }

        public async ValueTask<WebSocketReceiveResult> ReceiveAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            while (true)
            {
                lock (_lock)
                {
                    if (_messageQueue.TryDequeue(out var message))
                    {
                        var bytes = Encoding.UTF8.GetBytes(message);
                        bytes.CopyTo(buffer);
                        return new WebSocketReceiveResult(
                            bytes.Length,
                            WebSocketMessageType.Text,
                            endOfMessage: true);
                    }
                }

                var messageAvailableTask = _messageAvailable.WaitAsync(cancellationToken);
                var timeoutTask = Task.Delay(TimeSpan.FromMilliseconds(100), cancellationToken);
                if (await Task.WhenAny(messageAvailableTask, timeoutTask) == messageAvailableTask)
                {
                    await messageAvailableTask;
                    continue;
                }

                cancellationToken.ThrowIfCancellationRequested();

                lock (_lock)
                {
                    if (_messageQueue.TryDequeue(out var message))
                    {
                        var bytes = Encoding.UTF8.GetBytes(message);
                        bytes.CopyTo(buffer);
                        return new WebSocketReceiveResult(
                            bytes.Length,
                            WebSocketMessageType.Text,
                            endOfMessage: true);
                    }
                }

                return new WebSocketReceiveResult(
                    0,
                    WebSocketMessageType.Close,
                    endOfMessage: true,
                    WebSocketCloseStatus.NormalClosure,
                    "No more messages");
            }
        }

        public Task CloseAsync(WebSocketCloseStatus closeStatus, string? statusDescription, CancellationToken cancellationToken = default)
        {
            _connected = false;
            TransitionState(ConnectionState.Disconnected);
            return Task.CompletedTask;
        }

        public void MarkAuthenticated()
        {
            TransitionState(ConnectionState.Authenticated);
        }

        public void MarkSubscribed()
        {
            TransitionState(ConnectionState.Subscribed);
        }

        public void Reset()
        {
            _connected = false;
            TransitionState(ConnectionState.Disconnected);
        }

        public ValueTask DisposeAsync()
        {
            _connected = false;
            _messageAvailable.Dispose();
            return ValueTask.CompletedTask;
        }

        private void TransitionState(ConnectionState newState)
        {
            ConnectionState previous;
            lock (_lock)
            {
                previous = _state;
                _state = newState;
            }

            StateChanged?.Invoke(this, new ConnectionStateChangedEventArgs
            {
                PreviousState = previous,
                NewState = newState
            });
        }
    }
}
