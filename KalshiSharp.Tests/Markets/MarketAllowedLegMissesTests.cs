using System.Text.Json;
using FluentAssertions;
using KalshiSharp.Models.Responses;
using KalshiSharp.Serialization;
using Xunit;

namespace KalshiSharp.Tests.Markets;

public sealed class MarketAllowedLegMissesTests
{
    [Theory]
    [InlineData(",\"allowed_leg_misses\":0", 0)]
    [InlineData(",\"allowed_leg_misses\":2", 2)]
    [InlineData("", null)]
    public void MarketResponse_PreservesAllowedLegMisses(string field, int? expected)
    {
        var json = "{\"ticker\":\"MARKET\",\"event_ticker\":\"EVENT\",\"title\":\"Market\",\"status\":\"active\"" + field + "}";
        var market = JsonSerializer.Deserialize<MarketResponse>(json, KalshiJsonOptions.Default);

        market!.AllowedLegMisses.Should().Be(expected);
    }
}
