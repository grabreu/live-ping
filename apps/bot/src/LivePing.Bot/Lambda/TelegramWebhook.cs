using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Amazon.Lambda.APIGatewayEvents;
using LivePing.Bot.Infrastructure.Parameters;
using LivePing.Bot.Infrastructure.Telegram;
using LivePing.Bot.Lambda.ChatCommands;
using Microsoft.Extensions.DependencyInjection;

namespace LivePing.Bot.Lambda;

public class TelegramWebhook(IParameterStore parameterStore, IEnumerable<ITelegramChatCommand> chatCommands)
{
    public TelegramWebhook()
        : this(
            BotServices.Provider.GetRequiredService<IParameterStore>(),
            BotServices.Provider.GetServices<ITelegramChatCommand>())
    {
    }

    public async Task<APIGatewayHttpApiV2ProxyResponse> Handle(APIGatewayHttpApiV2ProxyRequest request)
    {
        if (!await HasValidSecret(request))
        {
            return new() { StatusCode = 401 };
        }

        var update = JsonSerializer.Deserialize<TelegramUpdate>(request.Body, JsonSerializerOptions.Web);

        if (update?.Message is not { Text: { } text } message)
        {
            return new() { StatusCode = 200 };
        }

        var parts = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var name = parts[0].Split('@')[0].TrimStart('/');

        var command = chatCommands.FirstOrDefault(c => c.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

        if (command is not null)
        {
            await command.ExecuteAsync(message.Chat.Id, parts[1..], CancellationToken.None);
        }

        return new() { StatusCode = 200 };
    }

    private async Task<bool> HasValidSecret(APIGatewayHttpApiV2ProxyRequest request)
    {
        if (request.Headers is not { } headers || !headers.TryGetValue("x-telegram-bot-api-secret-token", out var provided))
        {
            return false;
        }

        var expected = await parameterStore.GetAsync(TelegramParameters.WebhookSecret);

        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(provided), Encoding.UTF8.GetBytes(expected));
    }

    public sealed record TelegramUpdate(TelegramMessage? Message);
    public sealed record TelegramMessage(TelegramChat Chat, string? Text);
    public sealed record TelegramChat(long Id);
}
