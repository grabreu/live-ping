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

    [Fact]
    public async Task SaysThatTheChannelWasNotFound()
    {
        _sender.Send(Arg.Any<FollowStreamerCommand>(), Arg.Any<CancellationToken>()).Returns(FollowStreamerResult.NotFound);

        await _command.ExecuteAsync(42, ["@nobody", "start"], TestContext.Current.CancellationToken);

        await _telegramSender.Received(1).SendAsync(42, "Não achei o canal nobody na Twitch.", Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData]
    [InlineData("@streamer")]
    [InlineData("@", "start")]
    [InlineData("streamer", "start")]
    [InlineData("@streamer", "stop")]
    [InlineData("@streamer", "start", "now")]
    public async Task AsksForTheChannelWhenTheCommandIsInvalid(params string[] args)
    {
        await _command.ExecuteAsync(42, args, TestContext.Current.CancellationToken);

        await _sender.DidNotReceive().Send(Arg.Any<FollowStreamerCommand>(), Arg.Any<CancellationToken>());
        await _telegramSender.Received(1).SendAsync(42, "Qual canal? Envie assim:\n/twitch @streamer start", Arg.Any<CancellationToken>());
    }
}
