using System.Globalization;
using System.Text.Json;
using FluentAssertions;
using KalshiSharp.Models.Enums;
using KalshiSharp.Models.WebSocket;
using KalshiSharp.Serialization;
using Xunit;

namespace KalshiSharp.Tests.WebSockets;

public sealed class RfqBatchUpdateTests
{
    [Theory]
    [InlineData(",\"allowed_leg_misses\":0", 0)]
    [InlineData(",\"allowed_leg_misses\":2", 2)]
    [InlineData("", null)]
    public void Created_PreservesBatchLegsChildrenAndOptionalRule(string rule, int? expected)
    {
        var json = """
            {"type":"rfq_batch_created","sid":15,"seq":16,"msg":{
              "id":"batch-1","creator_id":"creator","created_ts":"2024-12-01T10:00:00Z",
              "legs":[{"event_ticker":"EVENT","market_ticker":"MARKET","side":"no","yes_settlement_value_dollars":"0.0000"}],
              "rfqs":[{"id":"rfq-1","market_ticker":"COMBO","event_ticker":"COMBO-EVENT","contracts_fp":"2.00","target_cost_dollars":"5.0000","mve_collection_ticker":"COLLECTION","leg_indices":[0]}]
            """ + rule + "}}";

        var update = JsonSerializer.Deserialize<WebSocketMessage>(json, KalshiJsonOptions.Default)
            .Should().BeOfType<RfqBatchCreatedUpdate>().Subject;

        update.Message.AllowedLegMisses.Should().Be(expected);
        update.Message.CreatedTs.Should().Be(DateTimeOffset.Parse("2024-12-01T10:00:00Z", CultureInfo.InvariantCulture));
        update.Message.Legs.Should().ContainSingle().Which.Side.Should().Be(OrderSide.No);
        update.Message.Legs[0].YesSettlementValueDollars.Should().Be("0.0000");
        var child = update.Message.Rfqs.Should().ContainSingle().Subject;
        child.LegIndices.Should().Equal(0);
        child.ContractsFp.Should().Be("2.00");
        child.TargetCostDollars.Should().Be("5.0000");
        child.MveCollectionTicker.Should().Be("COLLECTION");
    }

    [Fact]
    public void Deleted_PreservesClosedChildIds()
    {
        const string json = """
            {"type":"rfq_batch_deleted","sid":15,"seq":17,"msg":{"id":"batch-1","creator_id":"creator","rfq_ids":["rfq-1","rfq-2"],"deleted_ts":"2024-12-01T10:05:00Z"}}
            """;
        var update = JsonSerializer.Deserialize<WebSocketMessage>(json, KalshiJsonOptions.Default)
            .Should().BeOfType<RfqBatchDeletedUpdate>().Subject;

        update.Message.RfqIds.Should().Equal("rfq-1", "rfq-2");
        update.Message.DeletedTs.Should().Be(DateTimeOffset.Parse("2024-12-01T10:05:00Z", CultureInfo.InvariantCulture));
    }

    [Theory]
    [InlineData("rfq_created")]
    [InlineData("rfq_deleted")]
    [InlineData("quote_executed")]
    public void ChildMessages_PreserveOptionalBatchId(string type)
    {
        var fields = type == "quote_executed"
            ? "\"quote_id\":\"q\",\"rfq_id\":\"r\",\"quote_creator_id\":\"qc\",\"rfq_creator_id\":\"rc\",\"market_ticker\":\"m\""
            : "\"id\":\"r\",\"creator_id\":\"c\",\"market_ticker\":\"m\"";
        foreach (var batchId in new[] { ",\"rfq_batch_id\":\"b\"", "" })
        {
            var json = $"{{\"type\":\"{type}\",\"msg\":{{{fields}{batchId}}}}}";
            var message = JsonSerializer.Deserialize<WebSocketMessage>(json, KalshiJsonOptions.Default);
            var actual = message switch
            {
                RfqCreatedUpdate m => m.Message.RfqBatchId,
                RfqDeletedUpdate m => m.Message.RfqBatchId,
                QuoteExecutedUpdate m => m.Message.RfqBatchId,
                _ => throw new InvalidOperationException("Unexpected message type")
            };
            actual.Should().Be(batchId.Length == 0 ? null : "b");
        }
    }
    [Theory]
    [InlineData("batch_quote_created")]
    [InlineData("batch_quote_accepted")]
    public void BatchQuote_PreservesChildren(string type)
    {
        var json = $$$"""{"type":"{{{type}}}","msg":{"batch_quote_id":"bq","rfq_batch_id":"b","quote_creator_id":"qc","rfq_creator_id":"rc","accepted_side":"no","quotes":[{"quote_id":"q","rfq_id":"r","market_ticker":"m","no_bid_dollars":"0.8000","contracts_accepted_fp":"3.00"}],"subaccount":2}}""";
        var message = JsonSerializer.Deserialize<WebSocketMessage>(json, KalshiJsonOptions.Default);
        var quotes = message switch
        {
            BatchQuoteCreatedUpdate m => m.Message.Quotes,
            BatchQuoteAcceptedUpdate m => m.Message.Quotes,
            _ => throw new InvalidOperationException("Unexpected message type")
        };
        quotes.Should().ContainSingle().Which.NoBidDollars.Should().Be("0.8000");
        quotes[0].YesBidDollars.Should().BeNull();
        quotes[0].ContractsAcceptedFp.Should().Be("3.00");
    }

    [Fact]
    public void BestQuotes_PreservesMissingSide()
    {
        const string json = """{"type":"rfq_batch_best_quotes","msg":{"rfq_batch_id":"b","client_batch_id":"c","version":7,"yes_complete":false,"no_complete":true,"subaccount":3,"rfqs":[{"rfq_id":"r","market_ticker":"m","no_bid_dollars":"0.8000","contracts_fp":"4.00"}]}}""";
        var update = JsonSerializer.Deserialize<WebSocketMessage>(json, KalshiJsonOptions.Default).Should().BeOfType<RfqBatchBestQuotesUpdate>().Subject;
        update.Message.Version.Should().Be(7);
        update.Message.NoComplete.Should().BeTrue();
        update.Message.Subaccount.Should().Be(3);
        update.Message.Rfqs[0].ContractsFp.Should().Be("4.00");
        update.Message.Rfqs[0].YesBidDollars.Should().BeNull();
        update.Message.Rfqs[0].NoBidDollars.Should().Be("0.8000");
    }

    [Theory]
    [InlineData("rfq_batch_executed")]
    [InlineData("batch_quote_executed")]
    public void Executed_PreservesPartialOutcomes(string type)
    {
        var json = $$$"""{"type":"{{{type}}}","msg":{"batch_quote_id":"q","rfq_batch_id":"b","rfq_creator_id":"c","executed_rfq_ids":["r1"],"failed_rfq_ids":["r2"],"close_reason":"partially executed","subaccount":3}}""";
        var message = JsonSerializer.Deserialize<WebSocketMessage>(json, KalshiJsonOptions.Default);
        BatchExecutionBody body = message switch
        {
            RfqBatchExecutedUpdate m => m.Message,
            BatchQuoteExecutedUpdate m => m.Message,
            _ => throw new InvalidOperationException("Unexpected message type")
        };
        body.ExecutedRfqIds.Should().Equal("r1");
        body.FailedRfqIds.Should().Equal("r2");
        body.CloseReason.Should().Be("partially executed");
        if (message is RfqBatchExecutedUpdate rfq) rfq.Message.Subaccount.Should().Be(3);
        if (message is BatchQuoteExecutedUpdate quote) quote.Message.Subaccount.Should().Be(3);
    }
}
