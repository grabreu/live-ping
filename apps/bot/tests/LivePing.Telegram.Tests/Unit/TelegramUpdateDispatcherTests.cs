using NSubstitute;
using Telegram.Bot.Types;

namespace LivePing.Telegram.Tests.Unit;

public class TelegramUpdateDispatcherTests
{
    private readonly ITelegramCommand _command = Substitute.For<ITelegramCommand>();
    private readonly ITelegramMessageSender _sender = Substitute.For<ITelegramMessageSender>();
    private readonly TelegramUpdateDispatcher _dispatcher;

    public TelegramUpdateDispatcherTests()
    {
        _command.Name.Returns("twitch");
        _dispatcher = new TelegramUpdateDispatcher([_command], _sender);
    }

    [Theory]
    [InlineData("/twitch @gaules start")]
    [InlineData("/TWITCH   @gaules  start")]
    [InlineData("/twitch@grabreu_liveping_bot @gaules start")]
    public async Task RunsTheCommandWithItsArguments(string text)
    {
        var update = new Update() { Message = new Message { Chat = new Chat { Id = 42 }, Text = text } };

        await _dispatcher.DispatchAsync(update, TestContext.Current.CancellationToken);

        await _command.Received(1).ExecuteAsync(
            update.Message!,
            Arg.Is<string[]>(args => args.SequenceEqual(new[] { "@gaules", "start" })),
            Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("/start")]
    [InlineData("oi")]
    public async Task RepliesWithTheUsageForAnUnknownCommand(string text)
    {
        var update = new Update() { Message = new Message { Chat = new Chat { Id = 42 }, Text = text } };

        await _dispatcher.DispatchAsync(update, TestContext.Current.CancellationToken);

        await _sender.Received(1).SendTextAsync(42, "Uso: /twitch @username start", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task IgnoresAMessageWithoutText()
    {
        var update = new Update() { Message = new Message { Chat = new Chat { Id = 42 } } };

        await _dispatcher.DispatchAsync(update, TestContext.Current.CancellationToken);

        await _sender.DidNotReceive().SendTextAsync(Arg.Any<long>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }
}
