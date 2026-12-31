using LivePing.Bot.Features;
using LivePing.Bot.Infrastructure.Streaming;
using LivePing.Bot.Infrastructure.Telegram;
using Mediator;

namespace LivePing.Bot.Lambda.ChatCommands;

public sealed class TwitchChatCommand(ITelegramSender telegramSender, ISender sender) : ITelegramChatCommand
{
    public string Name => "twitch";

    public async Task ExecuteAsync(long chatId, string[] args, CancellationToken cancellationToken)
    {
        if (args.Length != 2
            || !args[0].StartsWith('@')
            || args[0].Length == 1
            || !args[1].Equals("start", StringComparison.OrdinalIgnoreCase))
        {
            await telegramSender.SendAsync(chatId, "Qual canal? Envie assim:\n/twitch @streamer start", cancellationToken);
            return;
        }

        var name = args[0][1..];

        var result = await sender.Send(new FollowStreamerCommand(chatId, StreamingPlatform.Twitch, name), cancellationToken);

        var reply = result == FollowStreamerResult.NotFound
            ? $"Não achei o canal {name} na Twitch."
            : $"Ok, vou avisar quando {name} entrar ao vivo.";

        await telegramSender.SendAsync(chatId, reply, cancellationToken);
    }
}
