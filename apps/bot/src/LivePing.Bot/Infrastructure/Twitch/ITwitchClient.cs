namespace LivePing.Bot.Infrastructure.Twitch;

public interface ITwitchClient
{
    Task<TwitchUser?> FindUserAsync(string login, CancellationToken cancellationToken);
    Task SubscribeAsync(string userId, CancellationToken cancellationToken);
}
