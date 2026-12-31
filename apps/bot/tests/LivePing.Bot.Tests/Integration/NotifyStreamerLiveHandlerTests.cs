using System.Text.Json;
using Amazon.DynamoDBv2;
using Amazon.Runtime;
using LivePing.Bot.Features;
using LivePing.Bot.Infrastructure.Streaming;
using LivePing.Bot.Infrastructure.Telegram;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Shouldly;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace LivePing.Bot.Tests.Integration;

public sealed class NotifyStreamerLiveHandlerTests : IDisposable
{
    private readonly WireMockServer _server = WireMockServer.Start();
    private readonly ITelegramSender _telegramSender = Substitute.For<ITelegramSender>();
    private readonly NotifyStreamerLiveCommand _command = new(StreamingPlatform.Twitch, "123", "Streamer", "https://www.twitch.tv/streamer");
    private readonly AmazonDynamoDBClient _dynamoDb;
    private readonly NotifyStreamerLiveHandler _handler;

    public NotifyStreamerLiveHandlerTests()
    {
        _server
            .Given(Request.Create().WithHeader("X-Amz-Target", "DynamoDB_20120810.Query").UsingPost())
            .RespondWith(Response.Create()
                .WithHeader("Content-Type", "application/x-amz-json-1.0")
                .WithBody("""{"Items":[{"streamer":{"S":"Twitch#123"},"chatId":{"N":"42"}},{"streamer":{"S":"Twitch#123"},"chatId":{"N":"43"}}]}"""));

        _dynamoDb = new AmazonDynamoDBClient(
            new BasicAWSCredentials("test", "test"),
            new AmazonDynamoDBConfig { ServiceURL = _server.Url, AuthenticationRegion = "us-east-2" });

        _handler = new NotifyStreamerLiveHandler(_dynamoDb, _telegramSender);
    }

    [Fact]
    public async Task SendsEachFollowerALinkToTheStreamer()
    {
        await _handler.Handle(_command, TestContext.Current.CancellationToken);

        await _telegramSender.Received(1).SendAsync(42, "Streamer entrou ao vivo! https://www.twitch.tv/streamer", Arg.Any<CancellationToken>());
        await _telegramSender.Received(1).SendAsync(43, "Streamer entrou ao vivo! https://www.twitch.tv/streamer", Arg.Any<CancellationToken>());

        var request = _server.LogEntries.ShouldHaveSingleItem().RequestMessage.ShouldNotBeNull();
        using var body = JsonDocument.Parse(request.Body.ShouldNotBeNull());
        body.RootElement.GetProperty("TableName").GetString().ShouldBe("live-ping-follows");
        body.RootElement.GetProperty("ExpressionAttributeValues").GetProperty(":streamer").GetProperty("S").GetString().ShouldBe("Twitch#123");
    }

    [Theory]
    [InlineData(typeof(HttpRequestException))]
    [InlineData(typeof(TaskCanceledException))]
    public async Task KeepsGoingWhenAChatCannotBeReached(Type exceptionType)
    {
        _telegramSender
            .SendAsync(42, Arg.Any<string>(), Arg.Any<CancellationToken>())
            .ThrowsAsync((Exception)Activator.CreateInstance(exceptionType)!);

        await _handler.Handle(_command, TestContext.Current.CancellationToken);

        await _telegramSender.Received(1).SendAsync(43, Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    public void Dispose()
    {
        _dynamoDb.Dispose();
        _server.Dispose();
    }
}
