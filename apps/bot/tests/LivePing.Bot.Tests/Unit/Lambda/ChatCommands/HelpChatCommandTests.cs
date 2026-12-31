using LivePing.Bot.Infrastructure.Telegram;
using LivePing.Bot.Lambda.ChatCommands;
using NSubstitute;

namespace LivePing.Bot.Tests.Unit.Lambda.ChatCommands;

public class HelpChatCommandTests
{
    [Fact]
    public async Task RepliesWithTheCommands()
    {
        var telegramSender = Substitute.For<ITelegramSender>();
        var command = new HelpChatCommand(telegramSender);

        await command.ExecuteAsync(42, [], TestContext.Current.CancellationToken);

        await telegramSender.Received(1).SendAsync(
            42,
            Arg.Is<string>(text => text.Contains("/twitch @streamer start") && text.Contains("/twitch @streamer stop")),
            Arg.Any<CancellationToken>());
    }
}
