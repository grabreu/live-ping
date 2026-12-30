using Telegram.Bot;

namespace LivePing.Telegram;

public sealed class TelegramMessageSender(ITelegramBotClient botClient) : ITelegramMessageSender
{
    public async Task SendTextAsync(long chatId, string text, CancellationToken cancellationToken = default)
    {
        await botClient.SendMessage(chatId, text, cancellationToken: cancellationToken);
    }
}
