using Mediator;

namespace LivePing.Subscriptions.Contracts;

public sealed record SubscribeToStreamerCommand(long ChatId, string Streamer) : ICommand;
