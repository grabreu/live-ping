using System.Net.Http.Json;
using LivePing.Bot.Infrastructure.Parameters;

namespace LivePing.Bot.Infrastructure.Telegram;

public sealed class TelegramSender(HttpClient client, IParameterStore parameterStore) : ITelegramSender
{
    public async Task SendAsync(long chatId, string text, CancellationToken cancellationToken)
    {
        var token = await parameterStore.GetAsync("/live-ping/telegram/bot-token");

        // The leading "./" keeps the ':' in the token from being read as a URI scheme.
        using var response = await client.PostAsJsonAsync(
            $"./bot{token}/sendMessage",
            new { chat_id = chatId, text },
            cancellationToken);

        response.EnsureSuccessStatusCode();
    }
}
