using LivePing.Bot.Features;
using LivePing.Bot.Infrastructure.Streaming;
using LivePing.Bot.Infrastructure.Telegram;
using LivePing.Bot.Lambda.ChatCommands;
using Mediator;
using NSubstitute;

namespace LivePing.Bot.Tests.Unit.Lambda.ChatCommands;

public class TwitchChatCommandTests
{
    private readonly ITelegramSender _telegramSender = Substitute.For<ITelegramSender>();
    private readonly ISender _sender = Substitute.For<ISender>();
    private readonly TwitchChatCommand _command;

    public TwitchChatCommandTests()
    {
        _command = new TwitchChatCommand(_telegramSender, _sender);
    }

    [Theory]
    [InlineData("start")]
    [InlineData("Start")]
    public async Task FollowsAndConfirmsTheStreamer(string action)
    {
        _sender.Send(Arg.Any<FollowStreamerCommand>(), Arg.Any<CancellationToken>()).Returns(FollowStreamerResult.Followed);

        await _command.ExecuteAsync(42, ["@streamer", action], TestContext.Current.CancellationToken);

        await _sender.Received(1).Send(new FollowStreamerCommand(42, StreamingPlatform.Twitch, "streamer"), Arg.Any<CancellationToken>());
        await _telegramSender.Received(1).SendAsync(42, "Ok, vou avisar quando streamer entrar ao vivo.", Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("stop")]
    [InlineData("Stop")]
    public async Task UnfollowsAndConfirmsTheStreamer(string action)
    {
        _sender.Send(Arg.Any<UnfollowStreamerCommand>(), Arg.Any<CancellationToken>()).Returns(UnfollowStreamerResult.Unfollowed);

        await _command.ExecuteAsync(42, ["@streamer", action], TestContext.Current.CancellationToken);

        await _sender.Received(1).Send(new UnfollowStreamerCommand(42, StreamingPlatform.Twitch, "streamer"), Arg.Any<CancellationToken>());
        await _telegramSender.Received(1).SendAsync(42, "Ok, não aviso mais quando streamer entrar ao vivo.", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SaysThatTheChatDoesNotFollowTheChannel()
    {
        _sender.Send(Arg.Any<UnfollowStreamerCommand>(), Arg.Any<CancellationToken>()).Returns(UnfollowStreamerResult.NotFollowing);

        await _command.ExecuteAsync(42, ["@streamer", "stop"], TestContext.Current.CancellationToken);

        await _telegramSender.Received(1).SendAsync(42, "Você não segue o canal streamer.", Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("start")]
    [InlineData("stop")]
    public async Task SaysThatTheChannelWasNotFound(string action)
    {
        _sender.Send(Arg.Any<FollowStreamerCommand>(), Arg.Any<CancellationToken>()).Returns(FollowStreamerResult.NotFound);
        _sender.Send(Arg.Any<UnfollowStreamerCommand>(), Arg.Any<CancellationToken>()).Returns(UnfollowStreamerResult.NotFound);

        await _command.ExecuteAsync(42, ["@nobody", action], TestContext.Current.CancellationToken);

        await _telegramSender.Received(1).SendAsync(42, "Não achei o canal nobody na Twitch.", Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData]
    [InlineData("@streamer")]
    [InlineData("@", "start")]
    [InlineData("streamer", "start")]
    [InlineData("@streamer", "pause")]
    [InlineData("@streamer", "start", "now")]
    public async Task AsksForTheChannelWhenTheCommandIsInvalid(params string[] args)
    {
        await _command.ExecuteAsync(42, args, TestContext.Current.CancellationToken);

        await _sender.DidNotReceive().Send(Arg.Any<FollowStreamerCommand>(), Arg.Any<CancellationToken>());
        await _sender.DidNotReceive().Send(Arg.Any<UnfollowStreamerCommand>(), Arg.Any<CancellationToken>());
        await _telegramSender.Received(1).SendAsync(
            42,
            "Qual canal? Envie assim:\n/twitch @streamer start\n/twitch @streamer stop",
            Arg.Any<CancellationToken>());
    }
}
