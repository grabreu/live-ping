namespace LivePing.Bot.Infrastructure.Telegram;

public interface ITelegramSender
{
    Task SendAsync(long chatId, string text, CancellationToken cancellationToken);
}
