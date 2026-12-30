using System.Text.Json;
using FluentAssertions;
using KalshiSharp.Http;
using KalshiSharp.Models.Requests;
using KalshiSharp.Models.Responses;
using KalshiSharp.Rest.Events;
using KalshiSharp.Serialization;
using Xunit;

namespace KalshiSharp.Tests.Events;

public sealed class EventForecastHistoryTests
{
    [Fact]
    public async Task Read_EncodesPathAndRepeatedPercentiles_AndParsesResponse()
    {
        var http = new RecordingHttpClient();
        var client = new EventClient(http);
        var query = new EventForecastHistoryQuery
        {
            Percentiles = [0, 9999], StartTimestamp = DateTimeOffset.FromUnixTimeSeconds(120),
            EndTimestamp = DateTimeOffset.FromUnixTimeSeconds(180), PeriodInterval = 1
        };
        var response = await client.GetForecastPercentileHistoryAsync("SERIES/1", "EVENT/1", query);
        http.Request!.Method.Should().Be(HttpMethod.Get);
        http.Request.Path.Should().Be("/trade-api/v2/series/SERIES%2F1/events/EVENT%2F1/forecast_percentile_history?percentiles=0&percentiles=9999&start_ts=120&end_ts=180&period_interval=1");
        var point = response.ForecastHistory.Should().ContainSingle().Subject;
        point.EventTicker.Should().Be("EVENT");
        point.EndPeriodTs.Should().Be(180);
        point.PercentilePoints.Should().ContainSingle().Which.RawNumericalForecast.Should().Be(12.125);
        point.PercentilePoints[0].FormattedForecast.Should().Be("12.13");
    }

    [Fact]
    public void Query_ValidatesPercentilesAndPeriodBounds()
    {
        var valid = new EventForecastHistoryQuery { Percentiles = [50], StartTimestamp = DateTimeOffset.FromUnixTimeSeconds(0), EndTimestamp = DateTimeOffset.FromUnixTimeSeconds(25000), PeriodInterval = 0 };
        valid.ToQueryString().Should().Contain("period_interval=0");
        Action tooLong = () => (valid with { EndTimestamp = DateTimeOffset.FromUnixTimeSeconds(25005) }).ToQueryString();
        Action unaligned = () => (valid with { EndTimestamp = DateTimeOffset.FromUnixTimeSeconds(1) }).ToQueryString();
        Action invalidPercentile = () => (valid with { Percentiles = [10000] }).ToQueryString();
        Action invalidInterval = () => (valid with { PeriodInterval = 5 }).ToQueryString();
        tooLong.Should().Throw<ArgumentException>();
        unaligned.Should().Throw<ArgumentException>();
        invalidPercentile.Should().Throw<ArgumentException>();
        invalidInterval.Should().Throw<ArgumentOutOfRangeException>();
    }

    private sealed class RecordingHttpClient : IKalshiHttpClient
    {
        public KalshiRequest? Request { get; private set; }
        public Task<TResponse> SendAsync<TResponse>(KalshiRequest request, CancellationToken cancellationToken = default) where TResponse : class
        {
            Request = request;
            const string json = """{"forecast_history":[{"event_ticker":"EVENT","end_period_ts":180,"period_interval":1,"percentile_points":[{"percentile":50,"raw_numerical_forecast":12.125,"numerical_forecast":12.13,"formatted_forecast":"12.13"}]}]}""";
            return Task.FromResult(JsonSerializer.Deserialize<TResponse>(json, KalshiJsonOptions.Default)!);
        }
        public Task SendAsync(KalshiRequest request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
