using System.Text.Json;
using FluentAssertions;
using KalshiSharp.Http;
using KalshiSharp.Models.Requests;
using KalshiSharp.Models.Responses;
using KalshiSharp.Rest.Portfolio;
using KalshiSharp.Serialization;
using NSubstitute;
using Xunit;

namespace KalshiSharp.Tests.Rest;

public sealed class IntraAccountTransferReadTests
{
    [Fact]
    public async Task List_UsesDocumentedRouteAndEncodesPagination()
    {
        var http = Substitute.For<IKalshiHttpClient>();
        var client = new PortfolioClient(http);
        await client.ListIntraAccountTransfersAsync(new IntraAccountTransferQuery { Limit = 500, Cursor = "a+/=" });
        _ = http.Received(1).SendAsync<IntraAccountTransfersResponse>(
            Arg.Is<KalshiRequest>(r => r.Method == HttpMethod.Get && r.Path == "/trade-api/v2/portfolio/intra_exchange_instance_transfers?limit=500&cursor=a%2B%2F%3D"),
            Arg.Any<CancellationToken>());
        new IntraAccountTransferQuery().ToQueryString().Should().BeEmpty();
        new IntraAccountTransferQuery { Limit = 1 }.ToQueryString().Should().Be("?limit=1");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(501)]
    public void List_RejectsInvalidLimit(int limit)
    {
        var client = new PortfolioClient(Substitute.For<IKalshiHttpClient>());
        Action act = () => client.ListIntraAccountTransfersAsync(new IntraAccountTransferQuery { Limit = limit });
        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public async Task Get_EscapesIdAndPropagatesErrors()
    {
        var http = Substitute.For<IKalshiHttpClient>();
        var error = new InvalidOperationException("not found");
        http.SendAsync<SingleIntraAccountTransferResponse>(Arg.Any<KalshiRequest>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<SingleIntraAccountTransferResponse>(error));
        var client = new PortfolioClient(http);
        var act = () => client.GetIntraAccountTransferAsync("id/a?b");
        (await act.Should().ThrowAsync<InvalidOperationException>()).Which.Should().BeSameAs(error);
        _ = http.Received(1).SendAsync<SingleIntraAccountTransferResponse>(
            Arg.Is<KalshiRequest>(r => r.Method == HttpMethod.Get && r.Path == "/trade-api/v2/portfolio/intra_exchange_instance_transfers/id%2Fa%3Fb"),
            Arg.Any<CancellationToken>());
        Action invalid = () => client.GetIntraAccountTransferAsync(" ");
        invalid.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData("failed")]
    [InlineData("future_status")]
    public void Responses_PreserveTransferFieldsAndStatuses(string status)
    {
        var transfer = """{"transfer_id":"transfer-1","source":"event_contract","destination":"margined","source_exchange_shard":0,"destination_exchange_shard":2,"amount":"1.2345","status":"STATUS","created_ts":1700000000}""".Replace("STATUS", status);
        var page = JsonSerializer.Deserialize<IntraAccountTransfersResponse>("{\"transfers\":[" + transfer + "],\"cursor\":\"next\"}", KalshiJsonOptions.Default)!;
        var item = page.Transfers.Should().ContainSingle().Subject;
        item.TransferId.Should().Be("transfer-1");
        item.Source.Should().Be("event_contract");
        item.Destination.Should().Be("margined");
        item.SourceExchangeShard.Should().Be(0);
        item.DestinationExchangeShard.Should().Be(2);
        item.Amount.Should().Be("1.2345");
        item.Status.Should().Be(status);
        item.CreatedTs.Should().Be(1700000000);
        item.ClientTransferId.Should().BeNull();
        page.Cursor.Should().Be("next");
        var single = JsonSerializer.Deserialize<SingleIntraAccountTransferResponse>("{\"transfer\":" + transfer.Replace("\"transfer_id\"", "\"client_transfer_id\":\"client-1\",\"transfer_id\"") + "}", KalshiJsonOptions.Default)!;
        single.Transfer.ClientTransferId.Should().Be("client-1");
        var lastPage = JsonSerializer.Deserialize<IntraAccountTransfersResponse>("{\"transfers\":[]}", KalshiJsonOptions.Default)!;
        lastPage.Cursor.Should().BeNull();
    }

    [Theory]
    [InlineData("/trade-api/v2/portfolio/intra_exchange_instance_transfers")]
    [InlineData("/trade-api/v2/portfolio/intra_exchange_instance_transfers/id")]
    public async Task TransferReads_UseDefaultReadTokenCost(string path)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        var classification = await RateLimitingDelegatingHandler.ClassifyAsync(request, 10, default);
        classification.IsWrite.Should().BeFalse();
        classification.IsBalanceRead.Should().BeFalse();
        classification.TokenCost.Should().Be(10);
    }
}
