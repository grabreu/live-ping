using System.Text.Json;
using Amazon.DynamoDBv2;
using Amazon.Runtime;
using LivePing.Subscriptions.Features;
using Shouldly;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace LivePing.Subscriptions.Tests.Integration;

public class CreateSubscriptionHandlerTests
{
    [Fact]
    public async Task PutsTheChatUnderTheStreamerInLowercase()
    {
        using var server = WireMockServer.Start();

        server
            .Given(Request.Create().WithHeader("X-Amz-Target", "DynamoDB_20120810.PutItem").UsingPost())
            .RespondWith(Response.Create()
                .WithHeader("Content-Type", "application/x-amz-json-1.0")
                .WithBody("{}"));

        using var dynamoDb = new AmazonDynamoDBClient(
            new BasicAWSCredentials("test", "test"),
            new AmazonDynamoDBConfig { ServiceURL = server.Url, AuthenticationRegion = "us-east-2" });

        var handler = new CreateSubscriptionHandler(dynamoDb);

        await handler.Handle(new CreateSubscriptionCommand(42, "Streamer"), TestContext.Current.CancellationToken);

        var request = server.LogEntries.ShouldHaveSingleItem().RequestMessage.ShouldNotBeNull();

        using var body = JsonDocument.Parse(request.Body.ShouldNotBeNull());
        body.RootElement.GetProperty("TableName").GetString().ShouldBe("live-ping-subscriptions");

        var item = body.RootElement.GetProperty("Item");
        item.GetProperty("streamer").GetProperty("S").GetString().ShouldBe("streamer");
        item.GetProperty("chatId").GetProperty("N").GetString().ShouldBe("42");
    }
}
