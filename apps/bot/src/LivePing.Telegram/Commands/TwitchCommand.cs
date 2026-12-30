using Telegram.Bot.Types;

namespace LivePing.Telegram.Commands;

public sealed class TwitchCommand(ITelegramMessageSender messageSender) : ITelegramCommand
{
    public const string Usage = "Uso: /twitch @username start";

    public string Name => "twitch";

    public async Task ExecuteAsync(Message message, string[] args, CancellationToken cancellationToken)
    {
        if (args.Length != 2 || !args[0].StartsWith('@') || args[0].Length == 1 || args[1] != "start")
        {
            await messageSender.SendTextAsync(message.Chat.Id, Usage, cancellationToken);
            return;
        }

        var username = args[0][1..];

        await messageSender.SendTextAsync(message.Chat.Id, $"Ok, vou avisar quando {username} entrar ao vivo.", cancellationToken);
    }
}
