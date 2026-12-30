using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Amazon.Lambda.APIGatewayEvents;
using LivePing.Bot.Secrets;
using Microsoft.Extensions.DependencyInjection;

namespace LivePing.Bot.Modules.Telegram.Features;

public sealed record Update(Message? Message);

public sealed record Message(Chat Chat);

public sealed record Chat(long Id);

public class ReceiveMessageFunction(ISecretStore secrets)
{
    private const string SecretHeader = "x-telegram-bot-api-secret-token";
    private const string SecretParameter = "/live-ping/telegram/webhook-secret";

    public ReceiveMessageFunction() : this(BotServices.Provider.GetRequiredService<ISecretStore>())
    {
    }

    public async Task<APIGatewayHttpApiV2ProxyResponse> Handle(APIGatewayHttpApiV2ProxyRequest request)
    {
        if (!await HasValidSecret(request))
        {
            return new() { StatusCode = 401 };
        }

        var update = JsonSerializer.Deserialize<Update>(request.Body, JsonSerializerOptions.Web);

        if (update?.Message is not { } message)
        {
            return new() { StatusCode = 200 };
        }

        return new()
        {
            StatusCode = 200,
            Headers = new Dictionary<string, string> { ["Content-Type"] = "application/json" },
            Body = JsonSerializer.Serialize(new { method = "sendMessage", chat_id = message.Chat.Id, text = "pong" })
        };
    }

    private async Task<bool> HasValidSecret(APIGatewayHttpApiV2ProxyRequest request)
    {
        string? provided = null;
        request.Headers?.TryGetValue(SecretHeader, out provided);

        if (provided is null)
        {
            return false;
        }

        var expected = await secrets.GetAsync(SecretParameter);

        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(provided), Encoding.UTF8.GetBytes(expected));
    }
}
