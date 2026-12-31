using LivePing.Bot.Infrastructure.Telegram;

namespace LivePing.Bot.Lambda.ChatCommands;

public sealed class StartChatCommand(ITelegramSender telegramSender) : ITelegramChatCommand
{
    public string Name => "start";

    public async Task ExecuteAsync(long chatId, string[] args, CancellationToken cancellationToken)
    {
        await telegramSender.SendAsync(chatId, HelpChatCommand.Text, cancellationToken);
    }
}
