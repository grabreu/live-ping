using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Amazon.Lambda.APIGatewayEvents;
using LivePing.Common.Secrets;
using LivePing.Telegram;
using Microsoft.Extensions.DependencyInjection;
using Telegram.Bot;
using Telegram.Bot.Types;

namespace LivePing.Bot.Functions;

public class TelegramWebhookFunction(ISecretStore secretStore, ITelegramUpdateDispatcher telegramUpdateDispatcher)
{
    public TelegramWebhookFunction()
        : this(
            BotServices.Provider.GetRequiredService<ISecretStore>(),
            BotServices.Provider.GetRequiredService<ITelegramUpdateDispatcher>())
    {
    }

    public async Task<APIGatewayHttpApiV2ProxyResponse> Handle(APIGatewayHttpApiV2ProxyRequest request)
    {
        if (!await HasValidSecret(request))
        {
            return new() { StatusCode = 401 };
        }

        var update = JsonSerializer.Deserialize<Update>(request.Body, JsonBotAPI.Options);

        if (update is null)
        {
            return new() { StatusCode = 200 };
        }

        await telegramUpdateDispatcher.DispatchAsync(update);

        return new() { StatusCode = 200 };
    }

    private async Task<bool> HasValidSecret(APIGatewayHttpApiV2ProxyRequest request)
    {
        string? provided = null;
        request.Headers?.TryGetValue("x-telegram-bot-api-secret-token", out provided);

        if (provided is null)
        {
            return false;
        }

        var expected = await secretStore.GetAsync("/live-ping/telegram/webhook-secret");

        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(provided), Encoding.UTF8.GetBytes(expected));
    }
}
