using LivePing.Subscriptions.Contracts;
using LivePing.Subscriptions.Features;
using Mediator;

namespace LivePing.Subscriptions.Integrations;

public sealed class SubscribeToStreamerHandler(ISender sender) : ICommandHandler<SubscribeToStreamerCommand>
{
    public async ValueTask<Unit> Handle(SubscribeToStreamerCommand command, CancellationToken cancellationToken)
    {
        return await sender.Send(new CreateSubscriptionCommand(command.ChatId, command.Streamer), cancellationToken);
    }
}
