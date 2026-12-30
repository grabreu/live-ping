using System.Text.Json;
using Amazon.DynamoDBv2;
using Amazon.Runtime;
using LivePing.Subscriptions.Contracts.Events;
using LivePing.Subscriptions.Integrations;
using LivePing.Twitch.Contracts.Events;
using Mediator;
using NSubstitute;
using Shouldly;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace LivePing.Subscriptions.Tests.Integration;

public class StreamerWentLiveHandlerTests
{
    [Fact]
    public async Task PublishesAnEventForEachChatThatFollowsTheStreamer()
    {
        using var server = WireMockServer.Start();

        server
            .Given(Request.Create().WithHeader("X-Amz-Target", "DynamoDB_20120810.Query").UsingPost())
            .RespondWith(Response.Create()
                .WithHeader("Content-Type", "application/x-amz-json-1.0")
                .WithBody("""{"Items":[{"streamer":{"S":"streamer"},"chatId":{"N":"42"}},{"streamer":{"S":"streamer"},"chatId":{"N":"43"}}]}"""));

        using var dynamoDb = new AmazonDynamoDBClient(
            new BasicAWSCredentials("test", "test"),
            new AmazonDynamoDBConfig { ServiceURL = server.Url, AuthenticationRegion = "us-east-2" });
        var publisher = Substitute.For<IPublisher>();

        var handler = new StreamerWentLiveHandler(dynamoDb, publisher);

        await handler.Handle(new StreamerWentLiveEvent("streamer"), TestContext.Current.CancellationToken);

        await publisher.Received(1).Publish(new FollowedStreamerWentLiveEvent(42, "streamer"), Arg.Any<CancellationToken>());
        await publisher.Received(1).Publish(new FollowedStreamerWentLiveEvent(43, "streamer"), Arg.Any<CancellationToken>());

        var request = server.LogEntries.ShouldHaveSingleItem().RequestMessage.ShouldNotBeNull();
        using var body = JsonDocument.Parse(request.Body.ShouldNotBeNull());
        body.RootElement.GetProperty("ExpressionAttributeValues").GetProperty(":streamer").GetProperty("S").GetString().ShouldBe("streamer");
    }
}
