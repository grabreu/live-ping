using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Amazon.Lambda.APIGatewayEvents;
using Amazon.Lambda.Core;
using LivePing.Bot.Features;
using LivePing.Bot.Infrastructure.Parameters;
using LivePing.Bot.Infrastructure.Streaming;
using Mediator;
using Microsoft.Extensions.DependencyInjection;

namespace LivePing.Bot.Lambda;

public class TwitchWebhook(IParameterStore parameterStore, ISender sender)
{
    private static readonly JsonSerializerOptions s_payloadOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };

    public TwitchWebhook()
        : this(
            BotServices.Provider.GetRequiredService<IParameterStore>(),
            BotServices.Provider.GetRequiredService<ISender>())
    {
    }

    public async Task<APIGatewayHttpApiV2ProxyResponse> Handle(APIGatewayHttpApiV2ProxyRequest request, ILambdaContext context)
    {
        if (!await HasValidSignature(request))
        {
            return new() { StatusCode = 403 };
        }

        var payload = JsonSerializer.Deserialize<TwitchWebhookPayload>(request.Body, s_payloadOptions);

        if (payload?.Challenge is { } challenge)
        {
            return new()
            {
                StatusCode = 200,
                Headers = new Dictionary<string, string> { ["Content-Type"] = "text/plain" },
                Body = challenge
            };
        }

        if (payload is not null)
        {
            await ProcessMessageAsync(request.Headers["twitch-eventsub-message-type"], payload, context.Logger);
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

        var secret = await parameterStore.GetAsync("/live-ping/twitch/webhook-secret");
        var hash = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(messageId + timestamp + request.Body));
        var expected = $"sha256={Convert.ToHexStringLower(hash)}";

        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(signature), Encoding.UTF8.GetBytes(expected));
    }

    private async Task ProcessMessageAsync(string messageType, TwitchWebhookPayload payload, ILambdaLogger logger)
    {
        switch (messageType)
        {
            case "notification" when payload is { Subscription.Type: "stream.online", Broadcaster: { } broadcaster }:
                var command = new NotifyStreamerLiveCommand(
                    StreamingPlatform.Twitch,
                    broadcaster.BroadcasterUserId,
                    broadcaster.BroadcasterUserName,
                    $"https://www.twitch.tv/{broadcaster.BroadcasterUserLogin}");

                await sender.Send(command, CancellationToken.None);
                break;

            case "revocation" when payload.Subscription is { } subscription:
                logger.LogWarning("Twitch revoked a {Type} subscription: {Status}", subscription.Type, subscription.Status);
                break;
        }
    }

    public sealed record TwitchWebhookPayload(
        string? Challenge,
        TwitchSubscription? Subscription,
        [property: JsonPropertyName("event")] TwitchBroadcaster? Broadcaster);
    public sealed record TwitchSubscription(string Type, string Status);
    public sealed record TwitchBroadcaster(string BroadcasterUserId, string BroadcasterUserLogin, string BroadcasterUserName);
}
