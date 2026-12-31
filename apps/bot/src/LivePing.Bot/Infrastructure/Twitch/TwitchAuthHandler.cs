using System.Net;
using LivePing.Bot.Infrastructure.Parameters;

namespace LivePing.Bot.Infrastructure.Twitch;

public sealed class TwitchAuthHandler(TwitchAuthProvider authProvider, IParameterStore parameterStore) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        request.Headers.Add("Client-Id", await parameterStore.GetAsync(TwitchParameters.ClientId));
        request.Headers.Authorization = new("Bearer", await authProvider.GetAccessTokenAsync(cancellationToken));

        var response = await base.SendAsync(request, cancellationToken);
        if (response.StatusCode != HttpStatusCode.Unauthorized)
        {
            return response;
        }

        response.Dispose();
        authProvider.Invalidate();
        request.Headers.Authorization = new("Bearer", await authProvider.GetAccessTokenAsync(cancellationToken));

        return await base.SendAsync(request, cancellationToken);
    }
}
