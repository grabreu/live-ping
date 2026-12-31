using System.Net.Http.Json;
using System.Text.Json.Serialization;
using LivePing.Bot.Infrastructure.Parameters;

namespace LivePing.Bot.Infrastructure.Twitch;

public sealed class TwitchAuthProvider(HttpClient client, IParameterStore parameterStore)
{
    private string? _cachedToken;
    private DateTimeOffset _expiresAt = DateTimeOffset.MinValue;

    public async Task<string> GetAccessTokenAsync(CancellationToken cancellationToken)
    {
        if (_cachedToken is not null && DateTimeOffset.UtcNow < _expiresAt)
        {
            return _cachedToken;
        }

        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["client_id"] = await parameterStore.GetAsync(TwitchParameters.ClientId),
            ["client_secret"] = await parameterStore.GetAsync(TwitchParameters.ClientSecret),
            ["grant_type"] = "client_credentials"
        });

        using var response = await client.PostAsync("oauth2/token", content, cancellationToken);
        response.EnsureSuccessStatusCode();

        var payload = await response.Content.ReadFromJsonAsync<TwitchTokenResponse>(cancellationToken);

        ArgumentNullException.ThrowIfNull(payload);

        var ttlSeconds = Math.Max(30, payload.ExpiresIn - 60);
        _cachedToken = payload.AccessToken;
        _expiresAt = DateTimeOffset.UtcNow.AddSeconds(ttlSeconds);

        return _cachedToken;
    }

    public void Invalidate()
    {
        _cachedToken = null;
        _expiresAt = DateTimeOffset.MinValue;
    }

    private sealed record TwitchTokenResponse(
        [property: JsonPropertyName("access_token")] string AccessToken,
        [property: JsonPropertyName("expires_in")] int ExpiresIn);
}
