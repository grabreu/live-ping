using Amazon.Lambda.APIGatewayEvents;
using Amazon.Lambda.Core;
using LivePing.Bot.Functions;
using LivePing.Common.Secrets;
using LivePing.Twitch.Contracts.Events;
using Mediator;
using NSubstitute;
using Shouldly;

namespace LivePing.Bot.Tests.Unit.Functions;

public class TwitchWebhookFunctionTests
{
    private readonly ISecretStore _secretStore = Substitute.For<ISecretStore>();
    private readonly IPublisher _publisher = Substitute.For<IPublisher>();
    private readonly ILambdaContext _context = Substitute.For<ILambdaContext>();
    private readonly TwitchWebhookFunction _function;

    public TwitchWebhookFunctionTests()
    {
        _secretStore.GetAsync("/live-ping/twitch/webhook-secret").Returns("webhook-secret");
        _function = new TwitchWebhookFunction(_secretStore, _publisher);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("sha256=0000")]
    public async Task RejectsARequestWithoutAValidSignature(string? signature)
    {
        var request = new APIGatewayHttpApiV2ProxyRequest
        {
            Body = """{"subscription":{"type":"stream.online","status":"enabled"},"event":{"broadcaster_user_login":"streamer"}}""",
            Headers = new Dictionary<string, string>
            {
                ["twitch-eventsub-message-id"] = "message-id",
                ["twitch-eventsub-message-timestamp"] = "2026-12-30T12:00:00Z",
                ["twitch-eventsub-message-type"] = "notification"
            }
        };

        if (signature is not null)
        {
            request.Headers["twitch-eventsub-message-signature"] = signature;
        }

        var response = await _function.Handle(request, _context);

        response.StatusCode.ShouldBe(403);
        await _publisher.DidNotReceive().Publish(Arg.Any<StreamerWentLiveEvent>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AnswersTheChallengeWithItsValue()
    {
        var request = new APIGatewayHttpApiV2ProxyRequest
        {
            Body = """{"challenge":"abc123","subscription":{"type":"stream.online","status":"webhook_callback_verification_pending"}}""",
            Headers = new Dictionary<string, string>
            {
                ["twitch-eventsub-message-id"] = "message-id",
                ["twitch-eventsub-message-timestamp"] = "2026-12-30T12:00:00Z",
                ["twitch-eventsub-message-signature"] = "sha256=c9c7e98dd2941148fbc1e493bb092a0727fb90578b535a21611a73dd00a54f15",
                ["twitch-eventsub-message-type"] = "webhook_callback_verification"
            }
        };

        var response = await _function.Handle(request, _context);

        response.StatusCode.ShouldBe(200);
        response.Body.ShouldBe("abc123");
        response.Headers["Content-Type"].ShouldBe("text/plain");
    }

    [Fact]
    public async Task PublishesThatTheStreamerWentLive()
    {
        var request = new APIGatewayHttpApiV2ProxyRequest
        {
            Body = """{"subscription":{"type":"stream.online","status":"enabled"},"event":{"broadcaster_user_login":"streamer"}}""",
            Headers = new Dictionary<string, string>
            {
                ["twitch-eventsub-message-id"] = "message-id",
                ["twitch-eventsub-message-timestamp"] = "2026-12-30T12:00:00Z",
                ["twitch-eventsub-message-signature"] = "sha256=796dc8e50d2629c5ebd77e3f7df9a9b812180b7e1e5188404c1569c36e84d1b2",
                ["twitch-eventsub-message-type"] = "notification"
            }
        };

        var response = await _function.Handle(request, _context);

        response.StatusCode.ShouldBe(204);
        await _publisher.Received(1).Publish(new StreamerWentLiveEvent("streamer"), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(
        "notification",
        """{"subscription":{"type":"channel.update","status":"enabled"},"event":{"broadcaster_user_login":"streamer"}}""",
        "sha256=ed084f7572b2c1889d33017bc71fe21c08417d6608af39302485d2f69e1d844d")]
    [InlineData(
        "revocation",
        """{"subscription":{"type":"stream.online","status":"authorization_revoked"}}""",
        "sha256=4c1f4b89029fb0dc83ef7ef6f7867c39a8d067e67197de6872881bc3d75979ac")]
    public async Task AcknowledgesOtherMessagesWithoutPublishing(string messageType, string body, string signature)
    {
        var request = new APIGatewayHttpApiV2ProxyRequest
        {
            Body = body,
            Headers = new Dictionary<string, string>
            {
                ["twitch-eventsub-message-id"] = "message-id",
                ["twitch-eventsub-message-timestamp"] = "2026-12-30T12:00:00Z",
                ["twitch-eventsub-message-signature"] = signature,
                ["twitch-eventsub-message-type"] = messageType
            }
        };

        var response = await _function.Handle(request, _context);

        response.StatusCode.ShouldBe(204);
        await _publisher.DidNotReceive().Publish(Arg.Any<StreamerWentLiveEvent>(), Arg.Any<CancellationToken>());
    }
}
