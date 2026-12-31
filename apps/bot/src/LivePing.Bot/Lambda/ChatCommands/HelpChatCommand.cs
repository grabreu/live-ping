using LivePing.Bot.Infrastructure.Telegram;

namespace LivePing.Bot.Lambda.ChatCommands;

public sealed class HelpChatCommand(ITelegramBotClient telegramClient) : ITelegramChatCommand
{
    public const string Text = """
        Comandos:

        /twitch @streamer start
        Avisar quando um canal da Twitch entrar ao vivo

        /twitch @streamer stop
        Parar de avisar sobre esse canal
        """;

    public string Name => "help";

    public async Task ExecuteAsync(long chatId, string[] args, CancellationToken cancellationToken)
    {
        await telegramClient.SendMessageAsync(chatId, Text, cancellationToken);
    }
}
