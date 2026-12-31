using LivePing.Bot.Infrastructure.Telegram;
using LivePing.Bot.Lambda.ChatCommands;
using NSubstitute;

namespace LivePing.Bot.Tests.Unit.Lambda.ChatCommands;

public class HelpChatCommandTests
{
    [Fact]
    public async Task RepliesWithTheCommands()
    {
        var telegramClient = Substitute.For<ITelegramBotClient>();
        var command = new HelpChatCommand(telegramClient);

        await command.ExecuteAsync(42, [], TestContext.Current.CancellationToken);

        await telegramClient.Received(1).SendMessageAsync(
            42,
            Arg.Is<string>(text => text.Contains("/twitch @streamer start") && text.Contains("/twitch @streamer stop")),
            Arg.Any<CancellationToken>());
    }
}
