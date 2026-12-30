using Amazon.DynamoDBv2;
using Microsoft.Extensions.DependencyInjection;

namespace LivePing.Subscriptions;

public static class SubscriptionsModule
{
    public static IServiceCollection AddSubscriptionsModule(this IServiceCollection services)
    {
        services.AddAWSService<IAmazonDynamoDB>();

        return services;
    }
}
