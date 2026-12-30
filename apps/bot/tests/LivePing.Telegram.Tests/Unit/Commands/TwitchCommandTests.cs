using LivePing.Subscriptions.Contracts;
using LivePing.Telegram.Commands;
using Mediator;
using NSubstitute;
using Telegram.Bot.Types;

namespace LivePing.Telegram.Tests.Unit.Commands;

public class TwitchCommandTests
{
    private readonly ITelegramMessageSender _sender = Substitute.For<ITelegramMessageSender>();
    private readonly ISender _mediator = Substitute.For<ISender>();
    private readonly TwitchCommand _command;

    public TwitchCommandTests()
    {
        _command = new TwitchCommand(_sender, _mediator);
    }

    [Fact]
    public async Task SubscribesAndConfirmsTheStreamer()
    {
        var message = new Message() { Chat = new Chat { Id = 42 } };

        await _command.ExecuteAsync(message, ["@gaules", "start"], TestContext.Current.CancellationToken);

        await _mediator.Received(1).Send(new SubscribeToStreamerCommand(42, "gaules"), Arg.Any<CancellationToken>());
        await _sender.Received(1).SendTextAsync(42, "Ok, vou avisar quando gaules entrar ao vivo.", Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData]
    [InlineData("@gaules")]
    [InlineData("@", "start")]
    [InlineData("gaules", "start")]
    [InlineData("@gaules", "stop")]
    [InlineData("@gaules", "start", "now")]
    public async Task AsksForTheChannelWhenTheCommandIsInvalid(params string[] args)
    {
        var message = new Message() { Chat = new Chat { Id = 42 } };

        await _command.ExecuteAsync(message, args, TestContext.Current.CancellationToken);

        await _mediator.DidNotReceive().Send(Arg.Any<SubscribeToStreamerCommand>(), Arg.Any<CancellationToken>());
        await _sender.Received(1).SendTextAsync(42, "Qual canal? Envie assim:\n/twitch @gaules start", Arg.Any<CancellationToken>());
    }
}
