using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using LivePing.Bot.Infrastructure.Parameters;

namespace LivePing.Bot.Infrastructure.Twitch;

public sealed class TwitchClient(HttpClient client, IParameterStore parameterStore) : ITwitchClient
{
    public async Task<TwitchUser?> FindUserAsync(string login, CancellationToken cancellationToken)
    {
        using var response = await client.GetAsync($"users?login={Uri.EscapeDataString(login)}", cancellationToken);

        // Twitch answers 400 when the name has characters a login cannot have.
        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();

        var users = await response.Content.ReadFromJsonAsync<HelixList<TwitchUser>>(cancellationToken);

        return users?.Data.Count > 0 ? users.Data[0] : null;
    }

    public async Task SubscribeAsync(string userId, CancellationToken cancellationToken)
    {
        var payload = new
        {
            type = "stream.online",
            version = "1",
            condition = new { broadcaster_user_id = userId },
            transport = new
            {
                method = "webhook",
                callback = await parameterStore.GetAsync(TwitchParameters.WebhookCallback),
                secret = await parameterStore.GetAsync(TwitchParameters.WebhookSecret)
            }
        };

        using var response = await client.PostAsJsonAsync("eventsub/subscriptions", payload, cancellationToken);

        // 409 means the subscription already exists.
        if (response.StatusCode != HttpStatusCode.Conflict)
        {
            response.EnsureSuccessStatusCode();
        }
    }

    private sealed record HelixList<T>([property: JsonPropertyName("data")] IReadOnlyList<T> Data);
}

public sealed record TwitchUser(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("login")] string Login,
    [property: JsonPropertyName("display_name")] string DisplayName);
