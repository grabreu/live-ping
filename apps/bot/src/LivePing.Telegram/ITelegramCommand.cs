using Telegram.Bot.Types;

namespace LivePing.Telegram;

public interface ITelegramCommand
{
    string Name { get; }
    string Usage { get; }
    string Description { get; }

    Task ExecuteAsync(Message message, string[] args, CancellationToken cancellationToken);
}
