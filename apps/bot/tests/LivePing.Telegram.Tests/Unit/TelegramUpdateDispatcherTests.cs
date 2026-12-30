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
        _command.Usage.Returns("/twitch @canal start");
        _command.Description.Returns("receber avisos");
        _dispatcher = new TelegramUpdateDispatcher([_command], _sender);
    }

    [Theory]
    [InlineData("/twitch @streamer start")]
    [InlineData("/TWITCH   @streamer  start")]
    [InlineData("/twitch@grabreu_liveping_bot @streamer start")]
    public async Task RunsTheCommandWithItsArguments(string text)
    {
        var update = new Update() { Message = new Message { Chat = new Chat { Id = 42 }, Text = text } };

        await _dispatcher.DispatchAsync(update, TestContext.Current.CancellationToken);

        await _command.Received(1).ExecuteAsync(
            update.Message!,
            Arg.Is<string[]>(args => args.SequenceEqual(new[] { "@streamer", "start" })),
            Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("/start")]
    [InlineData("/help")]
    [InlineData("/HELP@grabreu_liveping_bot")]
    public async Task RepliesWithTheHelp(string text)
    {
        var update = new Update() { Message = new Message { Chat = new Chat { Id = 42 }, Text = text } };

        await _dispatcher.DispatchAsync(update, TestContext.Current.CancellationToken);

        await _sender.Received(1).SendTextAsync(42, "Eu aviso quando um streamer entra ao vivo.\n\n/twitch @canal start: receber avisos", Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("oi")]
    [InlineData("/kick @streamer start")]
    public async Task RepliesThatTheCommandIsUnknown(string text)
    {
        var update = new Update() { Message = new Message { Chat = new Chat { Id = 42 }, Text = text } };

        await _dispatcher.DispatchAsync(update, TestContext.Current.CancellationToken);

        await _sender.Received(1).SendTextAsync(42, "Não conheço esse comando. Veja as opções em /help", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task IgnoresAMessageWithoutText()
    {
        var update = new Update() { Message = new Message { Chat = new Chat { Id = 42 } } };

        await _dispatcher.DispatchAsync(update, TestContext.Current.CancellationToken);

        await _sender.DidNotReceive().SendTextAsync(Arg.Any<long>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }
}
