using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using LivePing.Bot.Infrastructure.Parameters;

namespace LivePing.Bot.Infrastructure.Streaming;

public sealed class TwitchClient(HttpClient httpClient, IParameterStore parameterStore) : IStreamingClient
{
    private static readonly JsonSerializerOptions s_jsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };

    private string? _accessToken;

    public StreamingPlatform Platform => StreamingPlatform.Twitch;

    public async Task<Streamer?> FindStreamerAsync(string name, CancellationToken cancellationToken)
    {
        using var request = await CreateRequestAsync(HttpMethod.Get, $"users?login={Uri.EscapeDataString(name)}", cancellationToken);
        using var response = await httpClient.SendAsync(request, cancellationToken);

        // Twitch answers 400 when the name has characters a login cannot have.
        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();

        var users = await response.Content.ReadFromJsonAsync<UsersResponse>(s_jsonOptions, cancellationToken);

        return users?.Data.FirstOrDefault() is { } user ? new Streamer(user.Id, user.DisplayName) : null;
    }

    public async Task SubscribeAsync(string streamerId, CancellationToken cancellationToken)
    {
        var subscription = new
        {
            Type = "stream.online",
            Version = "1",
            Condition = new { BroadcasterUserId = streamerId },
            Transport = new
            {
                Method = "webhook",
                Callback = await parameterStore.GetAsync("/live-ping/twitch/webhook-callback"),
                Secret = await parameterStore.GetAsync("/live-ping/twitch/webhook-secret")
            }
        };

        using var request = await CreateRequestAsync(HttpMethod.Post, "eventsub/subscriptions", cancellationToken);
        request.Content = JsonContent.Create(subscription, options: s_jsonOptions);

        using var response = await httpClient.SendAsync(request, cancellationToken);

        // 409 means the subscription already exists.
        if (response.StatusCode != HttpStatusCode.Conflict)
        {
            response.EnsureSuccessStatusCode();
        }
    }

    private async Task<HttpRequestMessage> CreateRequestAsync(HttpMethod method, string path, CancellationToken cancellationToken)
    {
        var clientId = await parameterStore.GetAsync("/live-ping/twitch/client-id");

        _accessToken ??= await GetAccessTokenAsync(clientId, cancellationToken);

        var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);
        request.Headers.Add("Client-Id", clientId);

        return request;
    }

    private async Task<string> GetAccessTokenAsync(string clientId, CancellationToken cancellationToken)
    {
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["client_id"] = clientId,
            ["client_secret"] = await parameterStore.GetAsync("/live-ping/twitch/client-secret"),
            ["grant_type"] = "client_credentials"
        });

        using var response = await httpClient.PostAsync("https://id.twitch.tv/oauth2/token", content, cancellationToken);
        response.EnsureSuccessStatusCode();

        var token = await response.Content.ReadFromJsonAsync<TokenResponse>(s_jsonOptions, cancellationToken);

        return token!.AccessToken;
    }

    private sealed record UsersResponse(TwitchUser[] Data);
    private sealed record TwitchUser(string Id, string DisplayName);
    private sealed record TokenResponse(string AccessToken);
}
