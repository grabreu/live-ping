using Amazon.Lambda.APIGatewayEvents;
using Amazon.Lambda.Core;
using LivePing.Bot.Features;
using LivePing.Bot.Infrastructure.Parameters;
using LivePing.Bot.Infrastructure.Streaming;
using LivePing.Bot.Lambda;
using Mediator;
using NSubstitute;
using Shouldly;

namespace LivePing.Bot.Tests.Unit.Lambda;

public class TwitchWebhookTests
{
    private readonly IParameterStore _parameterStore = Substitute.For<IParameterStore>();
    private readonly ISender _sender = Substitute.For<ISender>();
    private readonly ILambdaContext _context = Substitute.For<ILambdaContext>();
    private readonly TwitchWebhook _webhook;

    public TwitchWebhookTests()
    {
        _parameterStore.GetAsync("/live-ping/twitch/webhook-secret").Returns("webhook-secret");
        _webhook = new TwitchWebhook(_parameterStore, _sender);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("sha256=0000")]
    public async Task RejectsARequestWithoutAValidSignature(string? signature)
    {
        var request = new APIGatewayHttpApiV2ProxyRequest
        {
            Body = """{"subscription":{"type":"stream.online","status":"enabled"},"event":{"broadcaster_user_id":"123","broadcaster_user_login":"streamer","broadcaster_user_name":"Streamer"}}""",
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

        var response = await _webhook.Handle(request, _context);

        response.StatusCode.ShouldBe(403);
        await _sender.DidNotReceive().Send(Arg.Any<NotifyStreamerLiveCommand>(), Arg.Any<CancellationToken>());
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

        var response = await _webhook.Handle(request, _context);

        response.StatusCode.ShouldBe(200);
        response.Body.ShouldBe("abc123");
        response.Headers["Content-Type"].ShouldBe("text/plain");
    }

    [Fact]
    public async Task NotifiesThatTheStreamerIsLive()
    {
        var request = new APIGatewayHttpApiV2ProxyRequest
        {
            Body = """{"subscription":{"type":"stream.online","status":"enabled"},"event":{"broadcaster_user_id":"123","broadcaster_user_login":"streamer","broadcaster_user_name":"Streamer"}}""",
            Headers = new Dictionary<string, string>
            {
                ["twitch-eventsub-message-id"] = "message-id",
                ["twitch-eventsub-message-timestamp"] = "2026-12-30T12:00:00Z",
                ["twitch-eventsub-message-signature"] = "sha256=29b67fb670fb0e9bd1085bc564a97d5e63dfaca091acab5f52386e57791ec2b3",
                ["twitch-eventsub-message-type"] = "notification"
            }
        };

        var response = await _webhook.Handle(request, _context);

        response.StatusCode.ShouldBe(204);
        await _sender.Received(1).Send(
            new NotifyStreamerLiveCommand(StreamingPlatform.Twitch, "123", "Streamer", "https://www.twitch.tv/streamer"),
            Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(
        "notification",
        """{"subscription":{"type":"channel.update","status":"enabled"},"event":{"broadcaster_user_id":"123","broadcaster_user_login":"streamer","broadcaster_user_name":"Streamer"}}""",
        "sha256=dc2a5efe64fa2a565e59368f09f3667ac7c670df94055b34f3ec0588c27cfed7")]
    [InlineData(
        "revocation",
        """{"subscription":{"type":"stream.online","status":"authorization_revoked"}}""",
        "sha256=4c1f4b89029fb0dc83ef7ef6f7867c39a8d067e67197de6872881bc3d75979ac")]
    public async Task AcknowledgesOtherMessagesWithoutNotifying(string messageType, string body, string signature)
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

        var response = await _webhook.Handle(request, _context);

        response.StatusCode.ShouldBe(204);
        await _sender.DidNotReceive().Send(Arg.Any<NotifyStreamerLiveCommand>(), Arg.Any<CancellationToken>());
    }
}
