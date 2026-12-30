using Mediator;

namespace LivePing.Twitch.Contracts.Events;

public sealed record StreamerWentLiveEvent(string Streamer) : INotification;
