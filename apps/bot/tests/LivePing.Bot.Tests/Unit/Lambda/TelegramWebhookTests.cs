using Amazon.Lambda.APIGatewayEvents;
using LivePing.Bot.Infrastructure.Parameters;
using LivePing.Bot.Lambda;
using LivePing.Bot.Lambda.ChatCommands;
using NSubstitute;
using Shouldly;

namespace LivePing.Bot.Tests.Unit.Lambda;

public class TelegramWebhookTests
{
    private readonly IParameterStore _parameterStore = Substitute.For<IParameterStore>();
    private readonly ITelegramChatCommand _command = Substitute.For<ITelegramChatCommand>();
    private readonly TelegramWebhook _webhook;

    public TelegramWebhookTests()
    {
        _parameterStore.GetAsync("/live-ping/telegram/webhook-secret").Returns("webhook-secret");
        _command.Name.Returns("twitch");
        _webhook = new TelegramWebhook(_parameterStore, [_command]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("wrong-secret")]
    public async Task RejectsARequestWithoutTheRightSecret(string? secret)
    {
        var request = new APIGatewayHttpApiV2ProxyRequest
        {
            Headers = new Dictionary<string, string>(),
            Body = """{"message":{"chat":{"id":42},"text":"/twitch @streamer start"}}"""
        };

        if (secret is not null)
        {
            request.Headers["x-telegram-bot-api-secret-token"] = secret;
        }

        var response = await _webhook.Handle(request);

        response.StatusCode.ShouldBe(401);
        await _command.DidNotReceive().ExecuteAsync(Arg.Any<long>(), Arg.Any<string[]>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("/twitch @streamer start")]
    [InlineData("/TWITCH   @streamer  start")]
    [InlineData("/twitch@grabreu_liveping_bot @streamer start")]
    public async Task RunsTheCommandWithItsArguments(string text)
    {
        var request = new APIGatewayHttpApiV2ProxyRequest
        {
            Headers = new Dictionary<string, string> { ["x-telegram-bot-api-secret-token"] = "webhook-secret" },
            Body = $$$"""{"update_id":1,"message":{"message_id":2,"date":0,"chat":{"id":42,"type":"private"},"text":"{{{text}}}"}}"""
        };

        var response = await _webhook.Handle(request);

        response.StatusCode.ShouldBe(200);
        await _command.Received(1).ExecuteAsync(
            42,
            Arg.Is<string[]>(args => args.SequenceEqual(new[] { "@streamer", "start" })),
            Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("""{"message":{"chat":{"id":42},"text":"oi"}}""")]
    [InlineData("""{"message":{"chat":{"id":42},"text":"/kick @streamer start"}}""")]
    [InlineData("""{"message":{"chat":{"id":42}}}""")]
    [InlineData("""{"edited_message":{"chat":{"id":42},"text":"/twitch @streamer start"}}""")]
    public async Task IgnoresAnythingThatIsNotAKnownCommand(string body)
    {
        var request = new APIGatewayHttpApiV2ProxyRequest
        {
            Headers = new Dictionary<string, string> { ["x-telegram-bot-api-secret-token"] = "webhook-secret" },
            Body = body
        };

        var response = await _webhook.Handle(request);

        response.StatusCode.ShouldBe(200);
        await _command.DidNotReceive().ExecuteAsync(Arg.Any<long>(), Arg.Any<string[]>(), Arg.Any<CancellationToken>());
    }
}
