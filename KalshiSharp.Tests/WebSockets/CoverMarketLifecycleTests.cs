using System.Text.Json;
using FluentAssertions;
using KalshiSharp.Models.WebSocket;
using KalshiSharp.Serialization;
using Xunit;

namespace KalshiSharp.Tests.WebSockets;

public sealed class CoverMarketLifecycleTests
{
    [Fact]
    public void Created_PreservesScheduleAndPriceStructure()
    {
        const string json = """{"type":"cover_market_lifecycle","sid":16,"seq":4,"sending_ts_ms":1669149841234,"msg":{"market_ticker":"KXRFQABC","event_type":"created","exchange_index":0,"open_ts":1796155000,"close_ts":1796155200,"price_level_structure":"linear_cent"}}""";
        var update = JsonSerializer.Deserialize<WebSocketMessage>(json, KalshiJsonOptions.Default).Should().BeOfType<CoverMarketLifecycleUpdate>().Subject;
        update.Sid.Should().Be(16);
        update.Sequence.Should().Be(4);
        update.Message.ExchangeIndex.Should().Be(0);
        update.Message.OpenTs.Should().Be(1796155000);
        update.Message.CloseTs.Should().Be(1796155200);
        update.Message.PriceLevelStructure.Should().Be("linear_cent");
        update.Message.IsDeactivated.Should().BeNull();
        update.Message.DeterminationTs.Should().BeNull();
    }

    [Fact]
    public void Determined_PreservesResultAndFixedPointValue()
    {
        const string json = """{"type":"cover_market_lifecycle","sid":16,"seq":4,"msg":{"market_ticker":"KXRFQABC","event_type":"determined","determination_ts":1796155200,"result":"no","settlement_value":"0.0000"}}""";
        var update = JsonSerializer.Deserialize<WebSocketMessage>(json, KalshiJsonOptions.Default).Should().BeOfType<CoverMarketLifecycleUpdate>().Subject;
        update.Message.DeterminationTs.Should().Be(1796155200);
        update.Message.Result.Should().Be("no");
        update.Message.SettlementValue.Should().Be("0.0000");
        update.Message.SettledTs.Should().BeNull();
    }

    [Fact]
    public void SettledAndUnknownEvents_PreserveFields()
    {
        const string json = """{"type":"cover_market_lifecycle","sid":16,"seq":4,"msg":{"market_ticker":"KXRFQABC","event_type":"future_event","settled_ts":1796155300,"is_deactivated":false}}""";
        var update = JsonSerializer.Deserialize<WebSocketMessage>(json, KalshiJsonOptions.Default).Should().BeOfType<CoverMarketLifecycleUpdate>().Subject;
        update.Message.EventType.Should().Be("future_event");
        update.Message.SettledTs.Should().Be(1796155300);
        update.Message.IsDeactivated.Should().BeFalse();
    }
}
