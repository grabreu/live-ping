using System.Text.Json;
using LivePing.Bot.Infrastructure.Parameters;
using LivePing.Bot.Infrastructure.Streaming;
using NSubstitute;
using Shouldly;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace LivePing.Bot.Tests.Integration;

public sealed class TwitchClientTests : IDisposable
{
    private readonly WireMockServer _server = WireMockServer.Start();
    private readonly HttpClient _httpClient;
    private readonly TwitchClient _client;

    public TwitchClientTests()
    {
        _server
            .Given(Request.Create().WithPath("/oauth2/token").UsingPost())
            .RespondWith(Response.Create().WithBody("""{"access_token":"app-token","expires_in":5011271,"token_type":"bearer"}"""));

        var parameterStore = Substitute.For<IParameterStore>();
        parameterStore.GetAsync("/live-ping/twitch/client-id").Returns("client-id");
        parameterStore.GetAsync("/live-ping/twitch/client-secret").Returns("client-secret");
        parameterStore.GetAsync("/live-ping/twitch/webhook-callback").Returns("https://example.com/twitch");
        parameterStore.GetAsync("/live-ping/twitch/webhook-secret").Returns("webhook-secret");

        _httpClient = new HttpClient(new RedirectHandler(new Uri(_server.Url!))) { BaseAddress = new Uri("https://api.twitch.tv/helix/") };
        _client = new TwitchClient(_httpClient, parameterStore);
    }

    [Fact]
    public async Task FindsTheStreamerByName()
    {
        _server
            .Given(Request.Create()
                .WithPath("/helix/users")
                .WithParam("login", "streamer")
                .WithHeader("Authorization", "Bearer app-token")
                .WithHeader("Client-Id", "client-id")
                .UsingGet())
            .RespondWith(Response.Create().WithBody("""{"data":[{"id":"123","login":"streamer","display_name":"Streamer"}]}"""));

        var streamer = await _client.FindStreamerAsync("streamer", TestContext.Current.CancellationToken);

        streamer.ShouldBe(new Streamer("123", "Streamer"));
    }

    [Theory]
    [InlineData(200, """{"data":[]}""")]
    [InlineData(400, """{"error":"Bad Request","status":400,"message":"Malformed query params."}""")]
    public async Task FindsNothingWhenTheChannelDoesNotExist(int statusCode, string body)
    {
        _server
            .Given(Request.Create().WithPath("/helix/users").UsingGet())
            .RespondWith(Response.Create().WithStatusCode(statusCode).WithBody(body));

        var streamer = await _client.FindStreamerAsync("nobody", TestContext.Current.CancellationToken);

        streamer.ShouldBeNull();
    }

    [Theory]
    [InlineData(202)]
    [InlineData(409)]
    public async Task SubscribesToTheStreamGoingOnline(int statusCode)
    {
        _server
            .Given(Request.Create().WithPath("/helix/eventsub/subscriptions").UsingPost())
            .RespondWith(Response.Create().WithStatusCode(statusCode));

        await _client.SubscribeAsync("123", TestContext.Current.CancellationToken);

        var request = _server.LogEntries[^1].RequestMessage.ShouldNotBeNull();
        using var body = JsonDocument.Parse(request.Body.ShouldNotBeNull());
        body.RootElement.GetProperty("type").GetString().ShouldBe("stream.online");
        body.RootElement.GetProperty("version").GetString().ShouldBe("1");
        body.RootElement.GetProperty("condition").GetProperty("broadcaster_user_id").GetString().ShouldBe("123");

        var transport = body.RootElement.GetProperty("transport");
        transport.GetProperty("method").GetString().ShouldBe("webhook");
        transport.GetProperty("callback").GetString().ShouldBe("https://example.com/twitch");
        transport.GetProperty("secret").GetString().ShouldBe("webhook-secret");
    }

    [Fact]
    public async Task FailsWhenTwitchRefusesTheSubscription()
    {
        _server
            .Given(Request.Create().WithPath("/helix/eventsub/subscriptions").UsingPost())
            .RespondWith(Response.Create().WithStatusCode(400));

        await Should.ThrowAsync<HttpRequestException>(
            () => _client.SubscribeAsync("123", TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task RequestsTheAccessTokenOnce()
    {
        _server
            .Given(Request.Create().WithPath("/helix/eventsub/subscriptions").UsingPost())
            .RespondWith(Response.Create().WithStatusCode(202));

        await _client.SubscribeAsync("123", TestContext.Current.CancellationToken);
        await _client.SubscribeAsync("456", TestContext.Current.CancellationToken);

        _server.LogEntries.Count(entry => entry.RequestMessage?.Path == "/oauth2/token").ShouldBe(1);
    }

    public void Dispose()
    {
        _httpClient.Dispose();
        _server.Dispose();
    }

    // The client calls two Twitch hosts, so every request is sent to the fake server instead.
    private sealed class RedirectHandler(Uri server) : DelegatingHandler(new HttpClientHandler())
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            request.RequestUri = new Uri(server, request.RequestUri!.PathAndQuery);

            return base.SendAsync(request, cancellationToken);
        }
    }
}
