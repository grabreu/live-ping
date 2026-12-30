using Telegram.Bot.Types;

namespace LivePing.Telegram;

public interface ITelegramCommand
{
    string Name { get; }

    Task ExecuteAsync(Message message, string[] args, CancellationToken cancellationToken);
}
