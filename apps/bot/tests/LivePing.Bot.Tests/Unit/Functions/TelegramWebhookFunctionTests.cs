using Amazon.Lambda.APIGatewayEvents;
using LivePing.Bot.Functions;
using LivePing.Common.Secrets;
using LivePing.Telegram;
using NSubstitute;
using Shouldly;
using Telegram.Bot.Types;

namespace LivePing.Bot.Tests.Unit.Functions;

public class TelegramWebhookFunctionTests
{
    private const string Secret = "webhook-secret";

    private readonly ISecretStore _secretStore = Substitute.For<ISecretStore>();
    private readonly ITelegramUpdateDispatcher _dispatcher = Substitute.For<ITelegramUpdateDispatcher>();
    private readonly TelegramWebhookFunction _function;

    public TelegramWebhookFunctionTests()
    {
        _secretStore.GetAsync("/live-ping/telegram/webhook-secret").Returns(Secret);
        _function = new TelegramWebhookFunction(_secretStore, _dispatcher);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("wrong-secret")]
    public async Task RejectsARequestWithoutTheRightSecret(string? secret)
    {
        var headers = new Dictionary<string, string>();
        if (secret is not null)
        {
            headers["x-telegram-bot-api-secret-token"] = secret;
        }
        var request = new APIGatewayHttpApiV2ProxyRequest() { Headers = headers };

        var response = await _function.Handle(request);

        response.StatusCode.ShouldBe(401);
        await _dispatcher.DidNotReceive().DispatchAsync(Arg.Any<Update>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DispatchesTheUpdate()
    {
        var request = new APIGatewayHttpApiV2ProxyRequest()
        {
            Headers = new Dictionary<string, string> { ["x-telegram-bot-api-secret-token"] = Secret },
            Body = """{"update_id":1,"message":{"message_id":2,"date":0,"chat":{"id":42,"type":"private"},"text":"/twitch @gaules start"}}"""
        };

        var response = await _function.Handle(request);

        response.StatusCode.ShouldBe(200);
        await _dispatcher.Received(1).DispatchAsync(
            Arg.Is<Update>(update => update.Message!.Id == 2 && update.Message.Chat.Id == 42 && update.Message.Text == "/twitch @gaules start"),
            Arg.Any<CancellationToken>());
    }
}
