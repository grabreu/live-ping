using Amazon.SimpleSystemsManagement;
using LivePing.Bot.Secrets;
using LivePing.Common.Secrets;
using Microsoft.Extensions.DependencyInjection;

namespace LivePing.Bot;

public static class DependencyInjection
{
    public static IServiceCollection AddSecretStore(this IServiceCollection services)
    {
        services.AddAWSService<IAmazonSimpleSystemsManagement>();
        services.AddSingleton<ISecretStore, SsmSecretStore>();

        return services;
    }
}
