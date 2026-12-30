using Amazon.Lambda.APIGatewayEvents;
using LivePing.Bot.Modules.Telegram.Features;
using LivePing.Bot.Secrets;
using NSubstitute;
using Shouldly;

namespace LivePing.Bot.Tests.Unit.Modules.Telegram.Features;

public class ReceiveMessageFunctionTests
{
    private const string Secret = "the-secret";

    private readonly ISecretStore _secretStore = Substitute.For<ISecretStore>();
    private readonly ReceiveMessageFunction _function;

    public ReceiveMessageFunctionTests()
    {
        _secretStore.GetAsync(Arg.Any<string>()).Returns(Secret);
        _function = new ReceiveMessageFunction(_secretStore);
    }

    [Fact]
    public async Task RejectsARequestWithoutASecret()
    {
        var request = new APIGatewayHttpApiV2ProxyRequest
        {
            Headers = new Dictionary<string, string>(),
            Body = "{}"
        };

        var response = await _function.Handle(request);

        response.StatusCode.ShouldBe(401);
    }

    [Fact]
    public async Task RejectsARequestWithAWrongSecret()
    {
        var request = new APIGatewayHttpApiV2ProxyRequest
        {
            Headers = new Dictionary<string, string> { ["x-telegram-bot-api-secret-token"] = "wrong" },
            Body = "{}"
        };

        var response = await _function.Handle(request);

        response.StatusCode.ShouldBe(401);
    }

    [Fact]
    public async Task IgnoresAnUpdateWithoutAMessage()
    {
        var request = new APIGatewayHttpApiV2ProxyRequest
        {
            Headers = new Dictionary<string, string> { ["x-telegram-bot-api-secret-token"] = Secret },
            Body = "{}"
        };

        var response = await _function.Handle(request);

        response.StatusCode.ShouldBe(200);
        response.Body.ShouldBeNull();
    }

    [Fact]
    public async Task RepliesPongToTheChatOfTheMessage()
    {
        var request = new APIGatewayHttpApiV2ProxyRequest
        {
            Headers = new Dictionary<string, string> { ["x-telegram-bot-api-secret-token"] = Secret },
            Body = """{"message":{"chat":{"id":42}}}"""
        };

        var response = await _function.Handle(request);

        response.StatusCode.ShouldBe(200);
        response.Body.ShouldBe("""{"method":"sendMessage","chat_id":42,"text":"pong"}""");
    }
}
