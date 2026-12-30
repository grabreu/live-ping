using LivePing.Common.Secrets;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;

namespace LivePing.Telegram.Tests.Unit;

public class TelegramModuleTests
{
    [Fact]
    public void ResolvesTheDispatcher()
    {
        var secretStore = Substitute.For<ISecretStore>();
        secretStore.GetAsync("/live-ping/telegram/bot-token").Returns("123:abc");

        using var provider = new ServiceCollection()
            .AddSingleton(secretStore)
            .AddTelegramModule()
            .BuildServiceProvider();

        var dispatcher = provider.GetService<ITelegramUpdateDispatcher>();

        dispatcher.ShouldNotBeNull();
    }
}
