using System.Text.Json;
using LivePing.Bot.Infrastructure.Parameters;
using LivePing.Bot.Infrastructure.Telegram;
using NSubstitute;
using Shouldly;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace LivePing.Bot.Tests.Integration;

public class TelegramBotClientTests
{
    [Fact]
    public async Task SendsTheTextToTheChat()
    {
        using var server = WireMockServer.Start();

        server
            .Given(Request.Create().WithPath("/bot123:abc/sendMessage").UsingPost())
            .RespondWith(Response.Create().WithBody("""{"ok":true}"""));

        using var client = new HttpClient { BaseAddress = new Uri(server.Url!) };
        var parameterStore = Substitute.For<IParameterStore>();
        parameterStore.GetAsync("/live-ping/telegram/bot-token").Returns("123:abc");

        var telegramClient = new TelegramBotClient(client, parameterStore);

        await telegramClient.SendMessageAsync(42, "hello", TestContext.Current.CancellationToken);

        var request = server.LogEntries.ShouldHaveSingleItem().RequestMessage.ShouldNotBeNull();
        using var body = JsonDocument.Parse(request.Body.ShouldNotBeNull());
        body.RootElement.GetProperty("chat_id").GetInt64().ShouldBe(42);
        body.RootElement.GetProperty("text").GetString().ShouldBe("hello");
    }

    [Fact]
    public async Task FailsWhenTelegramRefusesTheMessage()
    {
        using var server = WireMockServer.Start();

        server
            .Given(Request.Create().UsingPost())
            .RespondWith(Response.Create().WithStatusCode(403));

        using var client = new HttpClient { BaseAddress = new Uri(server.Url!) };
        var parameterStore = Substitute.For<IParameterStore>();
        parameterStore.GetAsync("/live-ping/telegram/bot-token").Returns("123:abc");

        var telegramClient = new TelegramBotClient(client, parameterStore);

        await Should.ThrowAsync<HttpRequestException>(
            () => telegramClient.SendMessageAsync(42, "hello", TestContext.Current.CancellationToken));
    }
}
