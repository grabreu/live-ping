using LivePing.Bot.Infrastructure.Telegram;

namespace LivePing.Bot.Lambda.ChatCommands;

public sealed class StartChatCommand(ITelegramBotClient telegramClient) : ITelegramChatCommand
{
    public string Name => "start";

    public async Task ExecuteAsync(long chatId, string[] args, CancellationToken cancellationToken)
    {
        await telegramClient.SendMessageAsync(chatId, HelpChatCommand.Text, cancellationToken);
    }
}
