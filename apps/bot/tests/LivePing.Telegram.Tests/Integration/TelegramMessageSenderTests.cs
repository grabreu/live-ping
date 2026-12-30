using System.Text.Json;
using Shouldly;
using Telegram.Bot;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace LivePing.Telegram.Tests.Integration;

public class TelegramMessageSenderTests
{
    [Fact]
    public async Task SendsTheTextToTheChat()
    {
        using var server = WireMockServer.Start();

        server
            .Given(Request.Create().WithPath("/bot123:abc/sendMessage").UsingPost())
            .RespondWith(Response.Create()
                .WithHeader("Content-Type", "application/json")
                .WithBody("""{"ok":true,"result":{"message_id":1,"date":0,"chat":{"id":42,"type":"private"},"text":"hello"}}"""));

        var sender = new TelegramMessageSender(new TelegramBotClient(new TelegramBotClientOptions("123:abc", server.Url)));

        await sender.SendTextAsync(42, "hello", TestContext.Current.CancellationToken);

        var request = server.LogEntries.ShouldHaveSingleItem().RequestMessage.ShouldNotBeNull();
        using var body = JsonDocument.Parse(request.Body.ShouldNotBeNull());
        body.RootElement.GetProperty("chat_id").GetInt64().ShouldBe(42);
        body.RootElement.GetProperty("text").GetString().ShouldBe("hello");
    }
}
