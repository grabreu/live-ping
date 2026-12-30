using Telegram.Bot.Types;

namespace LivePing.Telegram;

public interface ITelegramUpdateDispatcher
{
    Task DispatchAsync(Update update, CancellationToken cancellationToken = default);
}
