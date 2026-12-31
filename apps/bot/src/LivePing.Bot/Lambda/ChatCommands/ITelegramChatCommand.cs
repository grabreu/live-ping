namespace LivePing.Bot.Lambda.ChatCommands;

public interface ITelegramChatCommand
{
    string Name { get; }

    Task ExecuteAsync(long chatId, string[] args, CancellationToken cancellationToken);
}
