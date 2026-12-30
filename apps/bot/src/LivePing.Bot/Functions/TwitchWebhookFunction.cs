using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Amazon.Lambda.APIGatewayEvents;
using Amazon.Lambda.Core;
using LivePing.Common.Secrets;
using LivePing.Twitch.Contracts.Events;
using Mediator;
using Microsoft.Extensions.DependencyInjection;

namespace LivePing.Bot.Functions;

public sealed record TwitchWebhookPayload(
    string? Challenge,
    TwitchSubscription? Subscription,
    [property: JsonPropertyName("event")] TwitchBroadcaster? Broadcaster);

public sealed record TwitchSubscription(string Type, string Status);

public sealed record TwitchBroadcaster(string BroadcasterUserLogin);

public class TwitchWebhookFunction(ISecretStore secretStore, IPublisher publisher)
{
    private static readonly JsonSerializerOptions s_payloadOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };

    public TwitchWebhookFunction()
        : this(
            BotServices.Provider.GetRequiredService<ISecretStore>(),
            BotServices.Provider.GetRequiredService<IPublisher>())
    {
    }

    public async Task<APIGatewayHttpApiV2ProxyResponse> Handle(APIGatewayHttpApiV2ProxyRequest request, ILambdaContext context)
    {
        if (!await HasValidSignature(request))
        {
            return new() { StatusCode = 403 };
        }

        var payload = JsonSerializer.Deserialize<TwitchWebhookPayload>(request.Body, s_payloadOptions);

        request.Headers.TryGetValue("twitch-eventsub-message-type", out var messageType);

        switch (messageType)
        {
            case "webhook_callback_verification" when payload?.Challenge is { } challenge:
                return new()
                {
                    StatusCode = 200,
                    Headers = new Dictionary<string, string> { ["Content-Type"] = "text/plain" },
                    Body = challenge
                };

            case "notification" when payload is { Subscription.Type: "stream.online", Broadcaster: { } broadcaster }:
                await publisher.Publish(new StreamerWentLiveEvent(broadcaster.BroadcasterUserLogin));
                break;

            case "revocation" when payload?.Subscription is { } subscription:
                context.Logger.LogWarning("Twitch revoked a {Type} subscription: {Status}", subscription.Type, subscription.Status);
                break;
        }

        return new() { StatusCode = 204 };
    }

    private async Task<bool> HasValidSignature(APIGatewayHttpApiV2ProxyRequest request)
    {
        if (request.Headers is not { } headers
            || !headers.TryGetValue("twitch-eventsub-message-id", out var messageId)
            || !headers.TryGetValue("twitch-eventsub-message-timestamp", out var timestamp)
            || !headers.TryGetValue("twitch-eventsub-message-signature", out var signature))
        {
            return false;
        }

        var secret = await secretStore.GetAsync("/live-ping/twitch/webhook-secret");
        var hash = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(messageId + timestamp + request.Body));
        var expected = $"sha256={Convert.ToHexStringLower(hash)}";

        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(signature), Encoding.UTF8.GetBytes(expected));
    }
}
