using LivePing.Common.Secrets;
using LivePing.Telegram.Commands;
using Microsoft.Extensions.DependencyInjection;
using Telegram.Bot;

namespace LivePing.Telegram;

public static class TelegramModule
{
    public static IServiceCollection AddTelegramModule(this IServiceCollection services)
    {
        services.AddSingleton<ITelegramBotClient>(provider =>
        {
            var secrets = provider.GetRequiredService<ISecretStore>();
            var token = secrets.GetAsync("/live-ping/telegram/bot-token").GetAwaiter().GetResult();
            return new TelegramBotClient(token);
        });

        services.AddSingleton<ITelegramMessageSender, TelegramMessageSender>();
        services.AddSingleton<ITelegramCommand, TwitchCommand>();
        services.AddSingleton<ITelegramUpdateDispatcher, TelegramUpdateDispatcher>();

        return services;
    }
}
