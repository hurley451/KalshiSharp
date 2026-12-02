using System.Text.Json;
using FluentAssertions;
using KalshiSharp.Http;
using KalshiSharp.Models.Enums;
using KalshiSharp.Models.Requests;
using KalshiSharp.Models.Responses;
using KalshiSharp.Rest.WeatherPoint;
using KalshiSharp.Serialization;
using Xunit;

namespace KalshiSharp.Tests.Rest;

public sealed class WeatherPointClientTests
{
    [Fact]
    public async Task GetAvailabilityAsync_UsesPublicAvailabilityRouteAndPreservesContract()
    {
        var httpClient = new RecordingHttpClient { Response = JsonSerializer.Deserialize<WeatherPointMarketAvailabilityResponse>("""
            {"enabled":true,"domains":[{"name":"conus","north":50.0,"south":24.0,"west":-125.0,"east":-66.0}],"variables":[{"variable":"max_temp","domains":["conus"]}],"max_window_days":2,"max_window_hours":24}
            """, KalshiJsonOptions.Default)! };
        var client = new WeatherPointClient(httpClient);

        var result = await client.GetAvailabilityAsync();

        httpClient.LastRequest!.Method.Should().Be(HttpMethod.Get);
        httpClient.LastRequest.Path.Should().Be("/trade-api/v2/weather_point_markets/availability");
        httpClient.LastRequest.Content.Should().BeNull();
        result.Variables.Should().ContainSingle().Which.Variable.Should().Be(WeatherPointVariable.MaxTemp);
        result.MaxWindowDays.Should().Be(2);
    }

    [Fact]
    public async Task CreateAsync_UsesExplicitWriteRouteAndPreservesOptionalThresholds()
    {
        var httpClient = new RecordingHttpClient { Response = new CreateWeatherPointMarketResponse
        { EventTicker = "EVENT", MarketTicker = "MARKET", Created = false, Latitude = 40.785, Longitude = -73.965 } };
        var client = new WeatherPointClient(httpClient);
        var request = new CreateWeatherPointMarketRequest
        { Latitude = 40.785, Longitude = -73.965, Variable = WeatherPointVariable.MaxTemp, StrikeType = WeatherPointStrikeType.Between, FloorValue = 60, CapValue = 75, Date = "2026-12-04", EndDate = "2026-12-05", StartHour = 23, EndHour = 3, Timezone = "America/New_York" };

        var result = await client.CreateAsync(request);

        httpClient.LastRequest!.Method.Should().Be(HttpMethod.Post);
        httpClient.LastRequest.Path.Should().Be("/trade-api/v2/weather_point_markets");
        httpClient.LastRequest.Content.Should().BeSameAs(request);
        JsonSerializer.Serialize(httpClient.LastRequest.Content, KalshiJsonOptions.Default).Should().Be(
            """{"latitude":40.785,"longitude":-73.965,"variable":"max_temp","strike_type":"between","floor_value":60,"cap_value":75,"date":"2026-12-04","end_date":"2026-12-05","start_hour":23,"end_hour":3,"timezone":"America/New_York"}""");
        result.Created.Should().BeFalse();
    }

    [Theory]
    [InlineData(-91d, -73d, 0, 1)]
    [InlineData(40d, -181d, 0, 1)]
    [InlineData(40d, -73d, -1, 1)]
    [InlineData(40d, -73d, 0, 25)]
    public async Task CreateAsync_RejectsOutOfRangeCoordinatesAndHoursBeforeDispatch(double latitude, double longitude, int startHour, int endHour)
    {
        var httpClient = new RecordingHttpClient { Response = new CreateWeatherPointMarketResponse { EventTicker = "E", MarketTicker = "M", Created = false, Latitude = 0, Longitude = 0 } };
        var request = new CreateWeatherPointMarketRequest { Latitude = latitude, Longitude = longitude, Variable = WeatherPointVariable.MaxTemp, StrikeType = WeatherPointStrikeType.Greater, FloorValue = 1, Date = "2026-12-04", StartHour = startHour, EndHour = endHour, Timezone = "America/New_York" };

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => new WeatherPointClient(httpClient).CreateAsync(request));
        httpClient.CallCount.Should().Be(0);
    }

    [Fact]
    public async Task CreateAsync_RejectsInvalidWindowAndConditionalThresholdsBeforeDispatch()
    {
        var httpClient = new RecordingHttpClient { Response = new CreateWeatherPointMarketResponse { EventTicker = "E", MarketTicker = "M", Created = false, Latitude = 0, Longitude = 0 } };
        var client = new WeatherPointClient(httpClient);
        var invalidRequests = new[]
        {
            new CreateWeatherPointMarketRequest { Latitude = 1, Longitude = 1, Variable = WeatherPointVariable.MaxTemp, StrikeType = WeatherPointStrikeType.Greater, Date = "2026-12-04", StartHour = 0, EndHour = 1, Timezone = "America/New_York" },
            new CreateWeatherPointMarketRequest { Latitude = 1, Longitude = 1, Variable = WeatherPointVariable.MaxTemp, StrikeType = WeatherPointStrikeType.Less, FloorValue = 1, Date = "2026-12-04", StartHour = 0, EndHour = 1, Timezone = "America/New_York" },
            new CreateWeatherPointMarketRequest { Latitude = 1, Longitude = 1, Variable = WeatherPointVariable.MaxTemp, StrikeType = WeatherPointStrikeType.Between, FloorValue = 2, CapValue = 1, Date = "2026-12-04", StartHour = 0, EndHour = 1, Timezone = "America/New_York" },
            new CreateWeatherPointMarketRequest { Latitude = 1, Longitude = 1, Variable = WeatherPointVariable.MaxTemp, StrikeType = WeatherPointStrikeType.Greater, FloorValue = 1, Date = "invalid", StartHour = 0, EndHour = 1, Timezone = "America/New_York" },
            new CreateWeatherPointMarketRequest { Latitude = 1, Longitude = 1, Variable = WeatherPointVariable.MaxTemp, StrikeType = WeatherPointStrikeType.Greater, FloorValue = 1, Date = "2026-12-04", EndDate = "2026-12-06", StartHour = 0, EndHour = 1, Timezone = "America/New_York" }
        };

        foreach (var request in invalidRequests)
            await Assert.ThrowsAsync<ArgumentException>(() => client.CreateAsync(request));

        httpClient.CallCount.Should().Be(0);
    }

    [Fact]
    public async Task CreateAsync_RejectsUnknownEnumValuesBeforeDispatch()
    {
        var httpClient = new RecordingHttpClient { Response = new CreateWeatherPointMarketResponse { EventTicker = "E", MarketTicker = "M", Created = false, Latitude = 0, Longitude = 0 } };
        var client = new WeatherPointClient(httpClient);
        var unknownVariable = new CreateWeatherPointMarketRequest { Latitude = 1, Longitude = 1, Variable = (WeatherPointVariable)99, StrikeType = WeatherPointStrikeType.Greater, FloorValue = 1, Date = "2026-12-04", StartHour = 0, EndHour = 1, Timezone = "America/New_York" };
        var unknownStrike = unknownVariable with { Variable = WeatherPointVariable.MaxTemp, StrikeType = (WeatherPointStrikeType)99 };

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.CreateAsync(unknownVariable));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.CreateAsync(unknownStrike));
        httpClient.CallCount.Should().Be(0);
    }

    private sealed class RecordingHttpClient : IKalshiHttpClient
    {
        public required object Response { get; init; }
        public KalshiRequest? LastRequest { get; private set; }
        public int CallCount { get; private set; }

        public Task<TResponse> SendAsync<TResponse>(KalshiRequest request, CancellationToken cancellationToken = default)
            where TResponse : class
        {
            CallCount++;
            LastRequest = request;
            return Task.FromResult((TResponse)Response);
        }

        public Task SendAsync(KalshiRequest request, CancellationToken cancellationToken = default)
        {
            CallCount++;
            LastRequest = request;
            return Task.CompletedTask;
        }
    }
}
