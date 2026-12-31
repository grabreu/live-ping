using System.Globalization;
using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using LivePing.Bot.Infrastructure.Streaming;
using Mediator;

namespace LivePing.Bot.Features;

public enum FollowStreamerResult
{
    Followed,
    NotFound
}

public sealed record FollowStreamerCommand(long ChatId, StreamingPlatform Platform, string StreamerName) : ICommand<FollowStreamerResult>;

public sealed class FollowStreamerHandler(IEnumerable<IStreamingClient> streamingClients, IAmazonDynamoDB dynamoDb)
    : ICommandHandler<FollowStreamerCommand, FollowStreamerResult>
{
    public async ValueTask<FollowStreamerResult> Handle(FollowStreamerCommand command, CancellationToken cancellationToken)
    {
        var client = streamingClients.Single(c => c.Platform == command.Platform);

        var streamer = await client.FindStreamerAsync(command.StreamerName, cancellationToken);

        if (streamer is null)
        {
            return FollowStreamerResult.NotFound;
        }

        await client.SubscribeAsync(streamer.Id, cancellationToken);

        var request = new PutItemRequest
        {
            TableName = "live-ping-follows",
            Item = new()
            {
                ["streamer"] = new($"{command.Platform}#{streamer.Id}"),
                ["chatId"] = new() { N = command.ChatId.ToString(CultureInfo.InvariantCulture) },
                ["name"] = new(streamer.Name)
            }
        };

        await dynamoDb.PutItemAsync(request, cancellationToken);

        return FollowStreamerResult.Followed;
    }
}
