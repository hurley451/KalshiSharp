using System.Net;
using System.Security.Cryptography;
using System.Text;
using KalshiSharp.Auth;
using KalshiSharp.Configuration;
using KalshiSharp.DependencyInjection;
using KalshiSharp.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace KalshiSharp.Tests.Http;

public sealed class ReadHostRoutingTests
{
    [Theory]
    [InlineData(KalshiEnvironment.Production, "external-api-read.kalshi.com", "external-api.kalshi.com")]
    [InlineData(KalshiEnvironment.Demo, "external-api-read.demo.kalshi.co", "external-api.demo.kalshi.co")]
    public async Task BuiltInEnvironmentsRouteAndSignReadsAndWrites(KalshiEnvironment environment, string readHost, string tradingHost)
    {
        using var rsa = RSA.Create(2048);
        using var signer = new RsaPssRequestSigner("key", rsa.ExportPkcs8PrivateKeyPem());
        var transport = new RecordingHandler(rsa);
        using var http = new HttpClient(new SigningDelegatingHandler(signer, new SystemClock(), NullLogger<SigningDelegatingHandler>.Instance) { InnerHandler = transport });
        var client = new KalshiHttpClient(http, Options.Create(new KalshiClientOptions { Environment = environment }), NullLogger<KalshiHttpClient>.Instance);

        foreach (var method in new[] { HttpMethod.Get, HttpMethod.Post, HttpMethod.Put, HttpMethod.Delete })
        {
            await client.SendAsync(new KalshiRequest
            {
                Method = method,
                Path = "/trade-api/v2/portfolio/orders",
                QueryParameters = new Dictionary<string, string?> { ["cursor"] = "a/b +" }
            });
        }

        Assert.Equal(4, transport.Requests.Count);
        Assert.Equal(readHost, transport.Requests[0].Host);
        Assert.All(transport.Requests.Skip(1), request => Assert.Equal(tradingHost, request.Host));
        Assert.All(transport.Requests, request =>
        {
            Assert.Equal("/trade-api/v2/portfolio/orders", request.Path);
            Assert.Equal("?cursor=a%2Fb%20%2B", request.Query);
            Assert.True(request.ValidSignature);
        });
    }

    [Theory]
    [InlineData(KalshiEnvironment.Production)]
    [InlineData(KalshiEnvironment.Demo)]
    public async Task CustomBaseUriRemainsDestinationForEveryMethod(KalshiEnvironment environment)
    {
        using var rsa = RSA.Create(2048);
        using var signer = new RsaPssRequestSigner("key", rsa.ExportPkcs8PrivateKeyPem());
        var transport = new RecordingHandler(rsa);
        using var http = new HttpClient(new SigningDelegatingHandler(signer, new SystemClock(), NullLogger<SigningDelegatingHandler>.Instance) { InnerHandler = transport });
        var client = new KalshiHttpClient(http, Options.Create(new KalshiClientOptions { Environment = environment, BaseUri = new Uri("https://custom.example:8443") }), NullLogger<KalshiHttpClient>.Instance);
        foreach (var method in new[] { HttpMethod.Get, HttpMethod.Post })
            await client.SendAsync(new KalshiRequest { Method = method, Path = "/trade-api/v2/test" });
        Assert.All(transport.Requests, request => { Assert.Equal("custom.example", request.Host); Assert.Equal(8443, request.Port); Assert.True(request.ValidSignature); });
    }

    [Fact]
    public async Task DependencyInjectionRetriesReadOnSameHost()
    {
        using var rsa = RSA.Create(2048);
        var transport = new RecordingHandler(rsa, failFirst: true);
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddKalshiClient(options => { options.ApiKey = "key"; options.ApiSecret = rsa.ExportPkcs8PrivateKeyPem(); options.EnableRateLimiting = false; });
        services.AddHttpClient(ServiceCollectionExtensions.HttpClientName).ConfigurePrimaryHttpMessageHandler(() => transport);
        await using var provider = services.BuildServiceProvider();
        var client = provider.GetRequiredService<IKalshiHttpClient>();
        await client.SendAsync(new KalshiRequest { Method = HttpMethod.Get, Path = "/trade-api/v2/portfolio/balance", QueryParameters = new Dictionary<string, string?> { ["x"] = "1" } });
        Assert.Equal(2, transport.Requests.Count);
        Assert.All(transport.Requests, request => { Assert.Equal("external-api-read.kalshi.com", request.Host); Assert.Equal("?x=1", request.Query); Assert.True(request.ValidSignature); });
    }

    private sealed record RequestSnapshot(string Host, int Port, string Path, string Query, bool ValidSignature);

    private sealed class RecordingHandler(RSA rsa, bool failFirst = false) : HttpMessageHandler
    {
        public List<RequestSnapshot> Requests { get; } = [];
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var uri = request.RequestUri!;
            var timestamp = request.Headers.GetValues(RsaPssRequestSigner.AccessTimestampHeader).Single();
            var signature = Convert.FromBase64String(request.Headers.GetValues(RsaPssRequestSigner.AccessSignatureHeader).Single());
            var payload = Encoding.UTF8.GetBytes(timestamp + request.Method.Method + uri.AbsolutePath);
            var valid = rsa.VerifyData(payload, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pss);
            Requests.Add(new(uri.Host, uri.Port, uri.AbsolutePath, uri.Query, valid));
            return Task.FromResult(new HttpResponseMessage(failFirst && Requests.Count == 1 ? HttpStatusCode.InternalServerError : HttpStatusCode.OK) { Content = new StringContent("{}") });
        }
    }
}
