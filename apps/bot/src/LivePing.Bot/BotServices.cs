using LivePing.Subscriptions;
using LivePing.Telegram;
using Microsoft.Extensions.DependencyInjection;

namespace LivePing.Bot;

public static class BotServices
{
    public static IServiceProvider Provider { get; } = new ServiceCollection()
        .AddSecretStore()
        .AddMediator(options => options.ServiceLifetime = ServiceLifetime.Singleton)
        .AddTelegramModule()
        .AddSubscriptionsModule()
        .BuildServiceProvider();
}
