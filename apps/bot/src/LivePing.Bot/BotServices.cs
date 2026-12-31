using Amazon.DynamoDBv2;
using Amazon.SimpleSystemsManagement;
using LivePing.Bot.Infrastructure.Parameters;
using LivePing.Bot.Infrastructure.Streaming;
using LivePing.Bot.Infrastructure.Telegram;
using LivePing.Bot.Lambda.ChatCommands;
using Microsoft.Extensions.DependencyInjection;

namespace LivePing.Bot;

public static class BotServices
{
    public static IServiceProvider Provider { get; } = BuildProvider();

    private static ServiceProvider BuildProvider()
    {
        var services = new ServiceCollection();

        services.AddMediator(options => options.ServiceLifetime = ServiceLifetime.Singleton);

        services.AddAWSService<IAmazonDynamoDB>();
        services.AddAWSService<IAmazonSimpleSystemsManagement>();
        services.AddSingleton<IParameterStore, SsmParameterStore>();

        services
            .AddHttpClient<ITelegramSender, TelegramSender>(client =>
            {
                client.BaseAddress = new Uri("https://api.telegram.org/");
                client.Timeout = TimeSpan.FromSeconds(5);
            })
            .RemoveAllLoggers();
        services.AddSingleton<ITelegramChatCommand, TwitchChatCommand>();
        services.AddSingleton<ITelegramChatCommand, HelpChatCommand>();
        services.AddSingleton<ITelegramChatCommand, StartChatCommand>();

        services
            .AddHttpClient<IStreamingClient, TwitchClient>("Twitch", client =>
            {
                client.BaseAddress = new Uri("https://api.twitch.tv/helix/");
                client.Timeout = TimeSpan.FromSeconds(5);
            });

        return services.BuildServiceProvider();
    }
}
