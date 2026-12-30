using LivePing.Subscriptions.Contracts;
using Mediator;
using Telegram.Bot.Types;

namespace LivePing.Telegram.Commands;

public sealed class TwitchCommand(ITelegramMessageSender messageSender, ISender sender) : ITelegramCommand
{
    public string Name => "twitch";
    public string Usage => "/twitch @canal start";
    public string Description => "receber avisos de um canal da Twitch";

    public async Task ExecuteAsync(Message message, string[] args, CancellationToken cancellationToken)
    {
        if (args.Length != 2 || !args[0].StartsWith('@') || args[0].Length == 1 || args[1] != "start")
        {
            await messageSender.SendTextAsync(message.Chat.Id, "Qual canal? Envie assim:\n/twitch @streamer start", cancellationToken);
            return;
        }

        var username = args[0][1..];

        await sender.Send(new SubscribeToStreamerCommand(message.Chat.Id, username), cancellationToken);

        await messageSender.SendTextAsync(message.Chat.Id, $"Ok, vou avisar quando {username} entrar ao vivo.", cancellationToken);
    }
}
