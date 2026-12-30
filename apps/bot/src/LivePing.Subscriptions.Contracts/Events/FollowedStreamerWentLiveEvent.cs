using Mediator;

namespace LivePing.Subscriptions.Contracts.Events;

public sealed record FollowedStreamerWentLiveEvent(long ChatId, string Streamer) : INotification;
