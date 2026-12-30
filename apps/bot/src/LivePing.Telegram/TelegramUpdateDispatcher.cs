using LivePing.Telegram.Commands;
using Telegram.Bot.Types;

namespace LivePing.Telegram;

public sealed class TelegramUpdateDispatcher(IEnumerable<ITelegramCommand> commands, ITelegramMessageSender messageSender) : ITelegramUpdateDispatcher
{
    private readonly Dictionary<string, ITelegramCommand> _commands = commands.ToDictionary(command => command.Name, StringComparer.OrdinalIgnoreCase);

    public async Task DispatchAsync(Update update, CancellationToken cancellationToken = default)
    {
        if (update.Message is not { Text: { } text } message)
        {
            return;
        }

        var parts = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var name = parts[0].Split('@')[0].TrimStart('/');

        if (!_commands.TryGetValue(name, out var command))
        {
            await messageSender.SendTextAsync(message.Chat.Id, TwitchCommand.Usage, cancellationToken);
            return;
        }

        await command.ExecuteAsync(message, [.. parts.Skip(1)], cancellationToken);
    }
}
