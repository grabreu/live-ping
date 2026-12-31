using LivePing.Bot.Infrastructure.Telegram;

namespace LivePing.Bot.Lambda.ChatCommands;

public sealed class HelpChatCommand(ITelegramSender telegramSender) : ITelegramChatCommand
{
    public const string Text = """
        Comandos:

        /twitch @streamer start
        Avisar quando um canal da Twitch entrar ao vivo
        """;

    public string Name => "help";

    public async Task ExecuteAsync(long chatId, string[] args, CancellationToken cancellationToken)
    {
        await telegramSender.SendAsync(chatId, Text, cancellationToken);
    }
}
