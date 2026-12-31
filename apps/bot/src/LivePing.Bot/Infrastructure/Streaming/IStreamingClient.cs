namespace LivePing.Bot.Infrastructure.Streaming;

public interface IStreamingClient
{
    StreamingPlatform Platform { get; }

    Task<Streamer?> FindStreamerAsync(string name, CancellationToken cancellationToken);
    Task SubscribeAsync(string streamerId, CancellationToken cancellationToken);
}
