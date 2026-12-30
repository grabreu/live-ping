using LivePing.Subscriptions.Contracts;
using LivePing.Subscriptions.Features;
using LivePing.Subscriptions.Integrations;
using Mediator;
using NSubstitute;

namespace LivePing.Subscriptions.Tests.Unit.Integrations;

public class SubscribeToStreamerHandlerTests
{
    [Fact]
    public async Task CreatesTheSubscriptionForTheChatAndStreamer()
    {
        var sender = Substitute.For<ISender>();
        var handler = new SubscribeToStreamerHandler(sender);

        await handler.Handle(new SubscribeToStreamerCommand(42, "streamer"), TestContext.Current.CancellationToken);

        await sender.Received(1).Send(new CreateSubscriptionCommand(42, "streamer"), TestContext.Current.CancellationToken);
    }
}
