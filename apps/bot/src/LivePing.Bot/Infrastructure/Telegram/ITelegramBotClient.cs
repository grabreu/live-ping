namespace LivePing.Bot.Infrastructure.Telegram;

public interface ITelegramBotClient
{
    Task SendMessageAsync(long chatId, string text, CancellationToken cancellationToken);
}
