using System.Net.Http.Json;
using LivePing.Bot.Infrastructure.Parameters;

namespace LivePing.Bot.Infrastructure.Telegram;

public sealed class TelegramBotClient(HttpClient client, IParameterStore parameterStore) : ITelegramBotClient
{
    public async Task SendMessageAsync(long chatId, string text, CancellationToken cancellationToken)
    {
        var botToken = await parameterStore.GetAsync(TelegramParameters.BotToken);

        // The leading "./" keeps the ':' in the token from being read as a URI scheme.
        using var response = await client.PostAsJsonAsync(
            $"./bot{botToken}/sendMessage",
            new { chat_id = chatId, text },
            cancellationToken);

        response.EnsureSuccessStatusCode();
    }
}
