using System.Text.Json;
using Amazon.DynamoDBv2;
using Amazon.Runtime;
using LivePing.Bot.Features;
using LivePing.Bot.Infrastructure.Streaming;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Shouldly;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace LivePing.Bot.Tests.Integration;

public sealed class FollowStreamerHandlerTests : IDisposable
{
    private readonly WireMockServer _server = WireMockServer.Start();
    private readonly IStreamingClient _streamingClient = Substitute.For<IStreamingClient>();
    private readonly AmazonDynamoDBClient _dynamoDb;
    private readonly FollowStreamerHandler _handler;

    public FollowStreamerHandlerTests()
    {
        _server
            .Given(Request.Create().WithHeader("X-Amz-Target", "DynamoDB_20120810.PutItem").UsingPost())
            .RespondWith(Response.Create()
                .WithHeader("Content-Type", "application/x-amz-json-1.0")
                .WithBody("{}"));

        _dynamoDb = new AmazonDynamoDBClient(
            new BasicAWSCredentials("test", "test"),
            new AmazonDynamoDBConfig { ServiceURL = _server.Url, AuthenticationRegion = "us-east-2" });

        _streamingClient.Platform.Returns(StreamingPlatform.Twitch);
        _handler = new FollowStreamerHandler([_streamingClient], _dynamoDb);
    }

    [Fact]
    public async Task SubscribesAndSavesTheChatUnderTheStreamer()
    {
        _streamingClient.FindStreamerAsync("streamer", Arg.Any<CancellationToken>()).Returns(new Streamer("123", "Streamer"));

        var result = await _handler.Handle(
            new FollowStreamerCommand(42, StreamingPlatform.Twitch, "streamer"),
            TestContext.Current.CancellationToken);

        result.ShouldBe(FollowStreamerResult.Followed);
        await _streamingClient.Received(1).SubscribeAsync("123", Arg.Any<CancellationToken>());

        var request = _server.LogEntries.ShouldHaveSingleItem().RequestMessage.ShouldNotBeNull();
        using var body = JsonDocument.Parse(request.Body.ShouldNotBeNull());
        body.RootElement.GetProperty("TableName").GetString().ShouldBe("live-ping-follows");

        var item = body.RootElement.GetProperty("Item");
        item.GetProperty("streamer").GetProperty("S").GetString().ShouldBe("Twitch#123");
        item.GetProperty("chatId").GetProperty("N").GetString().ShouldBe("42");
        item.GetProperty("name").GetProperty("S").GetString().ShouldBe("Streamer");
    }

    [Fact]
    public async Task SavesNothingWhenTheStreamerDoesNotExist()
    {
        _streamingClient.FindStreamerAsync("nobody", Arg.Any<CancellationToken>()).Returns((Streamer?)null);

        var result = await _handler.Handle(
            new FollowStreamerCommand(42, StreamingPlatform.Twitch, "nobody"),
            TestContext.Current.CancellationToken);

        result.ShouldBe(FollowStreamerResult.NotFound);
        await _streamingClient.DidNotReceive().SubscribeAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
        _server.LogEntries.ShouldBeEmpty();
    }

    [Fact]
    public async Task SavesNothingWhenTheSubscriptionFails()
    {
        _streamingClient.FindStreamerAsync("streamer", Arg.Any<CancellationToken>()).Returns(new Streamer("123", "Streamer"));
        _streamingClient.SubscribeAsync("123", Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException("Twitch is down"));

        await Should.ThrowAsync<HttpRequestException>(async () => await _handler.Handle(
            new FollowStreamerCommand(42, StreamingPlatform.Twitch, "streamer"),
            TestContext.Current.CancellationToken));

        _server.LogEntries.ShouldBeEmpty();
    }

    public void Dispose()
    {
        _dynamoDb.Dispose();
        _server.Dispose();
    }
}
