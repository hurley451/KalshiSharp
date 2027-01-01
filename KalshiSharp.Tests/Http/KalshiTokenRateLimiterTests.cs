using FluentAssertions;
using KalshiSharp.Configuration;
using KalshiSharp.Http;
using KalshiSharp.RateLimiting;
using Xunit;

namespace KalshiSharp.Tests.Http;

public sealed class KalshiTokenRateLimiterTests
{
    [Fact]
    public async Task QuoteStatsRead_UsesDedicatedSingleRequestBucket()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "https://example.test/trade-api/v2/communications/quotes/stats?x=1");
        var classification = await RateLimitingDelegatingHandler.ClassifyAsync(request, 10, default);
        classification.IsQuoteStatsRead.Should().BeTrue();
        classification.TokenCost.Should().Be(1);

        await using var limiter = new KalshiTokenRateLimiter(new KalshiRateLimitOptions());
        await limiter.WaitAsync(classification);
        await limiter.WaitAsync(new RateLimitRequest { IsWrite = false, TokenCost = 1 });
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));
        var wait = async () => await limiter.WaitAsync(classification, cancellation.Token);
        await wait.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public void Defaults_MatchBasicTierWriteBucket()
    {
        var options = new KalshiRateLimitOptions();

        options.WriteTokensPerSecond.Should().Be(100);
        options.WriteTokenLimit.Should().Be(100);
        options.BalanceTokensPerSecond.Should().Be(1);
        options.BalanceTokenLimit.Should().Be(1);
    }

    [Fact]
    public async Task ReadAndWriteBuckets_AreIndependent()
    {
        await using var limiter = new KalshiTokenRateLimiter(new KalshiRateLimitOptions
        {
            ReadTokensPerSecond = 1,
            ReadTokenLimit = 1,
            WriteTokensPerSecond = 1,
            WriteTokenLimit = 1,
            QueueLimit = 5
        });

        await limiter.WaitAsync(new RateLimitRequest { IsWrite = false, TokenCost = 1 });
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        await limiter.WaitAsync(new RateLimitRequest { IsWrite = true, TokenCost = 1 });

        stopwatch.Elapsed.Should().BeLessThan(TimeSpan.FromMilliseconds(200));
    }

    [Fact]
    public async Task BalanceReadBucket_IsIndependentFromOtherReads()
    {
        await using var limiter = new KalshiTokenRateLimiter(new KalshiRateLimitOptions
        {
            ReadTokensPerSecond = 1,
            ReadTokenLimit = 1,
            BalanceTokensPerSecond = 1,
            BalanceTokenLimit = 1,
            QueueLimit = 5
        });

        await limiter.WaitAsync(new RateLimitRequest { IsWrite = false, IsBalanceRead = true, TokenCost = 1 });
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        await limiter.WaitAsync(new RateLimitRequest { IsWrite = false, TokenCost = 1 });

        stopwatch.Elapsed.Should().BeLessThan(TimeSpan.FromMilliseconds(200));
    }

    [Fact]
    public async Task ShardWriteBucket_IsIndependentFromUnscopedWrites()
    {
        await using var limiter = new KalshiTokenRateLimiter(new KalshiRateLimitOptions
        {
            ReadTokensPerSecond = 1,
            ReadTokenLimit = 1,
            WriteTokensPerSecond = 1,
            WriteTokenLimit = 1,
            QueueLimit = 5
        });

        await limiter.WaitAsync(new RateLimitRequest { IsWrite = true, TokenCost = 1 });
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        await limiter.WaitAsync(new RateLimitRequest { IsWrite = true, TokenCost = 1, ExchangeIndex = 2 });

        stopwatch.Elapsed.Should().BeLessThan(TimeSpan.FromMilliseconds(200));
    }

    [Fact]
    public async Task BatchCost_LargerThanQueueCapacity_WaitsInChunks()
    {
        await using var limiter = new KalshiTokenRateLimiter(new KalshiRateLimitOptions
        {
            ReadTokensPerSecond = 100,
            ReadTokenLimit = 100,
            WriteTokensPerSecond = 200,
            WriteTokenLimit = 200,
            QueueLimit = 100
        });

        await limiter.WaitAsync(new RateLimitRequest { IsWrite = true, TokenCost = 150 });
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(4));

        var action = async () => await limiter.WaitAsync(
            new RateLimitRequest { IsWrite = true, IsBatch = true, TokenCost = 250 },
            timeout.Token);

        await action.Should().NotThrowAsync();
    }

    [Fact]
    public async Task ClassifyAsync_UsesCurrentOrderCostsAndShardRules()
    {
        var cancel = new HttpRequestMessage(HttpMethod.Delete,
            "https://example.test/trade-api/v2/portfolio/events/orders/order-1?exchange_index=3");
        var createBatch = new HttpRequestMessage(HttpMethod.Post,
            "https://example.test/trade-api/v2/portfolio/events/orders/batched")
        {
            Content = new StringContent("""{"orders":[{"exchange_index":1},{"exchange_index":2}]}""")
        };
        var cancelBatch = new HttpRequestMessage(HttpMethod.Delete,
            "https://example.test/trade-api/v2/portfolio/events/orders/batched")
        {
            Content = new StringContent("""{"orders":[{"order_id":"one"},{"order_id":"two"}]}""")
        };
        var legacyCreate = new HttpRequestMessage(HttpMethod.Post,
            "https://example.test/trade-api/v2/portfolio/orders")
        {
            Content = new StringContent("{}")
        };

        var cancelResult = await RateLimitingDelegatingHandler.ClassifyAsync(cancel, 10, default);
        var batchResult = await RateLimitingDelegatingHandler.ClassifyAsync(createBatch, 10, default);
        var cancelBatchResult = await RateLimitingDelegatingHandler.ClassifyAsync(cancelBatch, 10, default);
        var legacyResult = await RateLimitingDelegatingHandler.ClassifyAsync(legacyCreate, 10, default);

        cancelResult.TokenCost.Should().Be(2);
        cancelResult.ExchangeIndex.Should().Be(3);
        batchResult.TokenCost.Should().Be(20);
        batchResult.IsBatch.Should().BeTrue();
        batchResult.ExchangeIndex.Should().BeNull();
        cancelBatchResult.TokenCost.Should().Be(4);
        cancelBatchResult.IsBatch.Should().BeTrue();
        legacyResult.TokenCost.Should().Be(100);
    }

    [Fact]
    public async Task ClassifyAsync_ReadsUseDefaultCost()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/trade-api/v2/markets");

        var result = await RateLimitingDelegatingHandler.ClassifyAsync(request, 17, default);

        result.IsWrite.Should().BeFalse();
        result.TokenCost.Should().Be(17);
        result.IsBalanceRead.Should().BeFalse();
    }

    [Theory]
    [InlineData("/trade-api/v2/cfbenchmarks/values?id=BRTI", 50)]
    [InlineData("https://example.test/trade-api/v2/cfbenchmarks/history/values?timespan=HOUR", 50)]
    [InlineData("/trade-api/v2/cfbenchmarks-other/values", 17)]
    [InlineData("/trade-api/v2/markets", 17)]
    public async Task ClassifyAsync_CfBenchmarksReadsUseFiftyTokens(string uri, int expectedCost)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        var result = await RateLimitingDelegatingHandler.ClassifyAsync(request, 17, default);
        result.IsWrite.Should().BeFalse();
        result.TokenCost.Should().Be(expectedCost);
    }

    [Fact]
    public async Task ClassifyAsync_BalanceReadsUseDedicatedBudget()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get,
            "https://example.test/trade-api/v2/portfolio/balance?subaccount=3");

        var result = await RateLimitingDelegatingHandler.ClassifyAsync(request, 17, default);

        result.IsWrite.Should().BeFalse();
        result.IsBalanceRead.Should().BeTrue();
        result.TokenCost.Should().Be(17);
    }

    [Fact]
    public async Task ClassifyAsync_CancelAllOrdersUsesSingleCancelWriteCost()
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Delete,
            "https://example.test/trade-api/v2/portfolio/events/orders?subaccount=3");

        var result = await RateLimitingDelegatingHandler.ClassifyAsync(
            request,
            defaultTokenCost: 10,
            maximumWriteTokenCost: 300,
            cancellationToken: default);

        result.IsWrite.Should().BeTrue();
        result.IsBatch.Should().BeTrue();
        result.ExchangeIndex.Should().BeNull();
        result.TokenCost.Should().Be(2);
    }

    [Fact]
    public async Task ClassifyAsync_CreateQuoteUsesDocumentedTwoTokenWriteCost()
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "https://example.test/trade-api/v2/communications/quotes")
        {
            Content = new StringContent("""{"rfq_id":"rfq-1"}""")
        };

        var result = await RateLimitingDelegatingHandler.ClassifyAsync(
            request,
            defaultTokenCost: 10,
            maximumWriteTokenCost: 300,
            cancellationToken: default);

        result.IsWrite.Should().BeTrue();
        result.IsBatch.Should().BeFalse();
        result.TokenCost.Should().Be(2);
    }
}
