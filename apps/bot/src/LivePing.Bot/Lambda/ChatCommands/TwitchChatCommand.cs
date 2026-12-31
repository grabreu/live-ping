using LivePing.Bot.Features;
using LivePing.Bot.Infrastructure.Streaming;
using LivePing.Bot.Infrastructure.Telegram;
using Mediator;

namespace LivePing.Bot.Lambda.ChatCommands;

public sealed class TwitchChatCommand(ITelegramSender telegramSender, ISender sender) : ITelegramChatCommand
{
    private const string Usage = "Qual canal? Envie assim:\n/twitch @streamer start\n/twitch @streamer stop";

    public string Name => "twitch";

    public async Task ExecuteAsync(long chatId, string[] args, CancellationToken cancellationToken)
    {
        if (args.Length != 2 || !args[0].StartsWith('@') || args[0].Length == 1)
        {
            await telegramSender.SendAsync(chatId, Usage, cancellationToken);
            return;
        }

        var name = args[0][1..];

        var reply = args[1].ToUpperInvariant() switch
        {
            "START" => await FollowAsync(chatId, name, cancellationToken),
            "STOP" => await UnfollowAsync(chatId, name, cancellationToken),
            _ => Usage
        };

        await telegramSender.SendAsync(chatId, reply, cancellationToken);
    }

    private async Task<string> FollowAsync(long chatId, string name, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new FollowStreamerCommand(chatId, StreamingPlatform.Twitch, name), cancellationToken);

        return result == FollowStreamerResult.NotFound
            ? $"Não achei o canal {name} na Twitch."
            : $"Ok, vou avisar quando {name} entrar ao vivo.";
    }

    private async Task<string> UnfollowAsync(long chatId, string name, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new UnfollowStreamerCommand(chatId, StreamingPlatform.Twitch, name), cancellationToken);

        return result switch
        {
            UnfollowStreamerResult.NotFound => $"Não achei o canal {name} na Twitch.",
            UnfollowStreamerResult.NotFollowing => $"Você não segue o canal {name}.",
            _ => $"Ok, não aviso mais quando {name} entrar ao vivo."
        };
    }
}
