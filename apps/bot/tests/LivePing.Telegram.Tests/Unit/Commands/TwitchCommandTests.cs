using LivePing.Telegram.Commands;
using NSubstitute;
using Telegram.Bot.Types;

namespace LivePing.Telegram.Tests.Unit.Commands;

public class TwitchCommandTests
{
    private readonly ITelegramMessageSender _sender = Substitute.For<ITelegramMessageSender>();
    private readonly TwitchCommand _command;

    public TwitchCommandTests()
    {
        _command = new TwitchCommand(_sender);
    }

    [Fact]
    public async Task ConfirmsTheStreamerToFollow()
    {
        var message = new Message() { Chat = new Chat { Id = 42 } };

        await _command.ExecuteAsync(message, ["@gaules", "start"], TestContext.Current.CancellationToken);

        await _sender.Received(1).SendTextAsync(42, "Ok, vou avisar quando gaules entrar ao vivo.", Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData]
    [InlineData("@gaules")]
    [InlineData("@", "start")]
    [InlineData("gaules", "start")]
    [InlineData("@gaules", "stop")]
    [InlineData("@gaules", "start", "now")]
    public async Task RepliesWithTheUsageForAnInvalidCommand(params string[] args)
    {
        var message = new Message() { Chat = new Chat { Id = 42 } };

        await _command.ExecuteAsync(message, args, TestContext.Current.CancellationToken);

        await _sender.Received(1).SendTextAsync(42, "Uso: /twitch @username start", Arg.Any<CancellationToken>());
    }
}
