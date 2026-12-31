using LivePing.Bot.Infrastructure.Telegram;
using LivePing.Bot.Lambda.ChatCommands;
using NSubstitute;

namespace LivePing.Bot.Tests.Unit.Lambda.ChatCommands;

public class StartChatCommandTests
{
    [Fact]
    public async Task RepliesWithTheHelpText()
    {
        var telegramSender = Substitute.For<ITelegramSender>();
        var command = new StartChatCommand(telegramSender);

        await command.ExecuteAsync(42, [], TestContext.Current.CancellationToken);

        await telegramSender.Received(1).SendAsync(42, HelpChatCommand.Text, Arg.Any<CancellationToken>());
    }
}
