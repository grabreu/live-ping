using LivePing.Bot.Infrastructure.Telegram;
using LivePing.Bot.Lambda.ChatCommands;
using NSubstitute;

namespace LivePing.Bot.Tests.Unit.Lambda.ChatCommands;

public class StartChatCommandTests
{
    [Fact]
    public async Task RepliesWithTheHelpText()
    {
        var telegramClient = Substitute.For<ITelegramBotClient>();
        var command = new StartChatCommand(telegramClient);

        await command.ExecuteAsync(42, [], TestContext.Current.CancellationToken);

        await telegramClient.Received(1).SendMessageAsync(42, HelpChatCommand.Text, Arg.Any<CancellationToken>());
    }
}
