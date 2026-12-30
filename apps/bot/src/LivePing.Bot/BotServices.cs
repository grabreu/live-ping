using Microsoft.Extensions.DependencyInjection;

namespace LivePing.Bot;

public static class BotServices
{
    public static IServiceProvider Provider { get; } = new ServiceCollection()
        .AddSecretStore()
        .BuildServiceProvider();
}
