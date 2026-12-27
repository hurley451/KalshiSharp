using System.Text.Json;
using FluentAssertions;
using KalshiSharp.Models.WebSocket;
using KalshiSharp.Serialization;
using Xunit;

namespace KalshiSharp.Tests.WebSockets;

public sealed class PythUpdateTests
{
    [Fact]
    public void Value_PreservesPrecisionAndTimestampUnits()
    {
        const string json = """{"type":"pyth_value","sending_ts_ms":1669149841234,"sid":1,"seq":42,"msg":{"underlying_ticker":"InterestRate.US2Y","value_usd":"4.25000000","source_ts_ms":1710000000100,"received_at":1710000000123}}""";
        var update = JsonSerializer.Deserialize<WebSocketMessage>(json, KalshiJsonOptions.Default).Should().BeOfType<PythValueUpdate>().Subject;
        update.Sid.Should().Be(1);
        update.Sequence.Should().Be(42);
        update.Message.ValueUsd.Should().Be("4.25000000");
        update.Message.SourceTsMs.Should().Be(1710000000100);
        update.Message.ReceivedAt.Should().Be(1710000000123);
    }

    [Fact]
    public void List_PreservesRequestIdAndTickers()
    {
        const string json = """{"type":"pyth_value_underlying_list","id":2,"sid":1,"seq":1,"msg":{"underlying_tickers":["Metal.XAU/USD","InterestRate.US2Y"]}}""";
        var update = JsonSerializer.Deserialize<WebSocketMessage>(json, KalshiJsonOptions.Default).Should().BeOfType<PythUnderlyingList>().Subject;
        update.Id.Should().Be(2);
        update.Message.UnderlyingTickers.Should().Equal("Metal.XAU/USD", "InterestRate.US2Y");
    }
}
