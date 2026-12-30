using LivePing.Subscriptions.Contracts.Events;
using LivePing.Telegram.Integrations;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Telegram.Bot.Exceptions;

namespace LivePing.Telegram.Tests.Unit.Integrations;

public class FollowedStreamerWentLiveHandlerTests
{
    [Fact]
    public async Task SendsTheChatALinkToTheStreamer()
    {
        var sender = Substitute.For<ITelegramMessageSender>();
        var handler = new FollowedStreamerWentLiveHandler(sender);

        await handler.Handle(new FollowedStreamerWentLiveEvent(42, "streamer"), TestContext.Current.CancellationToken);

        await sender.Received(1).SendTextAsync(42, "streamer entrou ao vivo! https://www.twitch.tv/streamer", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task IgnoresAChatThatCannotBeReached()
    {
        var sender = Substitute.For<ITelegramMessageSender>();
        sender.SendTextAsync(Arg.Any<long>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new ApiRequestException("Forbidden: bot was blocked by the user", 403));
        var handler = new FollowedStreamerWentLiveHandler(sender);

        await handler.Handle(new FollowedStreamerWentLiveEvent(42, "streamer"), TestContext.Current.CancellationToken);
    }
}
