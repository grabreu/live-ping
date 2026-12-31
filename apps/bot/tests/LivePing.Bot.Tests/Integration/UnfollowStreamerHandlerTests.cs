using System.Text.Json;
using Amazon.DynamoDBv2;
using Amazon.Runtime;
using LivePing.Bot.Features;
using LivePing.Bot.Infrastructure.Streaming;
using NSubstitute;
using Shouldly;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace LivePing.Bot.Tests.Integration;

public sealed class UnfollowStreamerHandlerTests : IDisposable
{
    private readonly WireMockServer _server = WireMockServer.Start();
    private readonly IStreamingClient _streamingClient = Substitute.For<IStreamingClient>();
    private readonly AmazonDynamoDBClient _dynamoDb;
    private readonly UnfollowStreamerHandler _handler;

    public UnfollowStreamerHandlerTests()
    {
        _dynamoDb = new AmazonDynamoDBClient(
            new BasicAWSCredentials("test", "test"),
            new AmazonDynamoDBConfig { ServiceURL = _server.Url, AuthenticationRegion = "us-east-2" });

        _streamingClient.Platform.Returns(StreamingPlatform.Twitch);
        _handler = new UnfollowStreamerHandler([_streamingClient], _dynamoDb);
    }

    [Fact]
    public async Task DeletesTheFollowOfTheChat()
    {
        RespondToDeleteWith("""{"Attributes":{"streamer":{"S":"Twitch#123"},"chatId":{"N":"42"},"name":{"S":"Streamer"}}}""");
        _streamingClient.FindStreamerAsync("streamer", Arg.Any<CancellationToken>()).Returns(new Streamer("123", "Streamer"));

        var result = await _handler.Handle(
            new UnfollowStreamerCommand(42, StreamingPlatform.Twitch, "streamer"),
            TestContext.Current.CancellationToken);

        result.ShouldBe(UnfollowStreamerResult.Unfollowed);

        var request = _server.LogEntries.ShouldHaveSingleItem().RequestMessage.ShouldNotBeNull();
        using var body = JsonDocument.Parse(request.Body.ShouldNotBeNull());
        body.RootElement.GetProperty("TableName").GetString().ShouldBe("live-ping-follows");
        body.RootElement.GetProperty("ReturnValues").GetString().ShouldBe("ALL_OLD");

        var key = body.RootElement.GetProperty("Key");
        key.GetProperty("streamer").GetProperty("S").GetString().ShouldBe("Twitch#123");
        key.GetProperty("chatId").GetProperty("N").GetString().ShouldBe("42");
    }

    [Fact]
    public async Task ReportsThatTheChatWasNotFollowing()
    {
        RespondToDeleteWith("{}");
        _streamingClient.FindStreamerAsync("streamer", Arg.Any<CancellationToken>()).Returns(new Streamer("123", "Streamer"));

        var result = await _handler.Handle(
            new UnfollowStreamerCommand(42, StreamingPlatform.Twitch, "streamer"),
            TestContext.Current.CancellationToken);

        result.ShouldBe(UnfollowStreamerResult.NotFollowing);
    }

    [Fact]
    public async Task DeletesNothingWhenTheStreamerDoesNotExist()
    {
        _streamingClient.FindStreamerAsync("nobody", Arg.Any<CancellationToken>()).Returns((Streamer?)null);

        var result = await _handler.Handle(
            new UnfollowStreamerCommand(42, StreamingPlatform.Twitch, "nobody"),
            TestContext.Current.CancellationToken);

        result.ShouldBe(UnfollowStreamerResult.NotFound);
        _server.LogEntries.ShouldBeEmpty();
    }

    public void Dispose()
    {
        _dynamoDb.Dispose();
        _server.Dispose();
    }

    private void RespondToDeleteWith(string body)
    {
        _server
            .Given(Request.Create().WithHeader("X-Amz-Target", "DynamoDB_20120810.DeleteItem").UsingPost())
            .RespondWith(Response.Create()
                .WithHeader("Content-Type", "application/x-amz-json-1.0")
                .WithBody(body));
    }
}
