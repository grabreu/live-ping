using Amazon.DynamoDBv2;
using Amazon.SimpleSystemsManagement;
using LivePing.Bot.Infrastructure.Parameters;
using LivePing.Bot.Infrastructure.Telegram;
using LivePing.Bot.Infrastructure.Twitch;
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

        AddAws(services);
        AddTelegram(services);
        AddChatCommands(services);
        AddTwitch(services);

        return services.BuildServiceProvider();
    }

    private static void AddAws(IServiceCollection services)
    {
        services.AddAWSService<IAmazonDynamoDB>();
        services.AddAWSService<IAmazonSimpleSystemsManagement>();
        services.AddSingleton<IParameterStore, SsmParameterStore>();
    }

    private static void AddTelegram(IServiceCollection services)
    {
        services
            .AddHttpClient<ITelegramBotClient, TelegramBotClient>(client =>
            {
                client.BaseAddress = new Uri(TelegramEndpoints.ApiBaseUrl);
                client.Timeout = TimeSpan.FromSeconds(5);
            })
            .RemoveAllLoggers();
    }

    private static void AddChatCommands(IServiceCollection services)
    {
        services.AddSingleton<ITelegramChatCommand, TwitchChatCommand>();
        services.AddSingleton<ITelegramChatCommand, HelpChatCommand>();
        services.AddSingleton<ITelegramChatCommand, StartChatCommand>();
    }

    private static void AddTwitch(IServiceCollection services)
    {
        services.AddHttpClient(nameof(TwitchAuthProvider), client =>
        {
            client.BaseAddress = new Uri(TwitchEndpoints.AuthBaseUrl);
            client.Timeout = TimeSpan.FromSeconds(5);
        });

        services.AddSingleton(provider => new TwitchAuthProvider(
            provider.GetRequiredService<IHttpClientFactory>().CreateClient(nameof(TwitchAuthProvider)),
            provider.GetRequiredService<IParameterStore>()));

        services.AddTransient<TwitchAuthHandler>();

        services
            .AddHttpClient<ITwitchClient, TwitchClient>(client =>
            {
                client.BaseAddress = new Uri(TwitchEndpoints.ApiBaseUrl);
                client.Timeout = TimeSpan.FromSeconds(5);
            })
            .AddHttpMessageHandler<TwitchAuthHandler>();
    }
}
