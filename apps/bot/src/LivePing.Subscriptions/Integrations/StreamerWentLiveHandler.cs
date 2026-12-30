using System.Globalization;
using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using LivePing.Subscriptions.Contracts.Events;
using LivePing.Twitch.Contracts.Events;
using Mediator;

namespace LivePing.Subscriptions.Integrations;

public sealed class StreamerWentLiveHandler(IAmazonDynamoDB dynamoDb, IPublisher publisher) : INotificationHandler<StreamerWentLiveEvent>
{
    public async ValueTask Handle(StreamerWentLiveEvent notification, CancellationToken cancellationToken)
    {
        var request = new QueryRequest
        {
            TableName = "live-ping-subscriptions",
            KeyConditionExpression = "streamer = :streamer",
            ExpressionAttributeValues = new() { [":streamer"] = new(notification.Streamer) }
        };

        await foreach (var page in dynamoDb.Paginators.Query(request).Responses.WithCancellation(cancellationToken))
        {
            foreach (var item in page.Items ?? [])
            {
                var chatId = long.Parse(item["chatId"].N, CultureInfo.InvariantCulture);

                await publisher.Publish(new FollowedStreamerWentLiveEvent(chatId, notification.Streamer), cancellationToken);
            }
        }
    }
}
