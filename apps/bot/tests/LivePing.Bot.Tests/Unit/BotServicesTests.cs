using LivePing.Bot.Infrastructure.Twitch;
using LivePing.Bot.Lambda;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace LivePing.Bot.Tests.Unit;

public class BotServicesTests
{
    [Fact]
    public void CreatesTheWebhooksTheWayLambdaDoes()
    {
        Environment.SetEnvironmentVariable("AWS_REGION", "us-east-2");
        Environment.SetEnvironmentVariable("AWS_ACCESS_KEY_ID", "test");
        Environment.SetEnvironmentVariable("AWS_SECRET_ACCESS_KEY", "test");

        Should.NotThrow(() => new TelegramWebhook());
        Should.NotThrow(() => new TwitchWebhook());
        Should.NotThrow(() => BotServices.Provider.GetRequiredService<ITwitchClient>());
    }
}
