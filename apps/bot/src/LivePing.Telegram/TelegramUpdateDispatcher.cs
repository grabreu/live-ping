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

        if (name.Equals("help", StringComparison.OrdinalIgnoreCase) || name.Equals("start", StringComparison.OrdinalIgnoreCase))
        {
            await SendHelpAsync(message.Chat.Id, cancellationToken);
            return;
        }

        if (!_commands.TryGetValue(name, out var command))
        {
            await messageSender.SendTextAsync(message.Chat.Id, "Não conheço esse comando. Veja as opções em /help", cancellationToken);
            return;
        }

        await command.ExecuteAsync(message, [.. parts.Skip(1)], cancellationToken);
    }

    private async Task SendHelpAsync(long chatId, CancellationToken cancellationToken)
    {
        var lines = _commands.Values.Select(command => $"{command.Usage}: {command.Description}");
        var text = $"Eu aviso quando um streamer entra ao vivo.\n\n{string.Join('\n', lines)}";

        await messageSender.SendTextAsync(chatId, text, cancellationToken);
    }
}
