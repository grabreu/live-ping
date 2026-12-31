using System.Globalization;
using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using LivePing.Bot.Infrastructure.Streaming;
using Mediator;

namespace LivePing.Bot.Features;

public enum UnfollowStreamerResult
{
    Unfollowed,
    NotFollowing,
    NotFound
}

public sealed record UnfollowStreamerCommand(long ChatId, StreamingPlatform Platform, string StreamerName) : ICommand<UnfollowStreamerResult>;

public sealed class UnfollowStreamerHandler(IEnumerable<IStreamingClient> streamingClients, IAmazonDynamoDB dynamoDb)
    : ICommandHandler<UnfollowStreamerCommand, UnfollowStreamerResult>
{
    public async ValueTask<UnfollowStreamerResult> Handle(UnfollowStreamerCommand command, CancellationToken cancellationToken)
    {
        var client = streamingClients.Single(c => c.Platform == command.Platform);

        var streamer = await client.FindStreamerAsync(command.StreamerName, cancellationToken);

        if (streamer is null)
        {
            return UnfollowStreamerResult.NotFound;
        }

        var request = new DeleteItemRequest
        {
            TableName = "live-ping-follows",
            Key = new()
            {
                ["streamer"] = new($"{command.Platform}#{streamer.Id}"),
                ["chatId"] = new() { N = command.ChatId.ToString(CultureInfo.InvariantCulture) }
            },
            ReturnValues = ReturnValue.ALL_OLD
        };

        var response = await dynamoDb.DeleteItemAsync(request, cancellationToken);

        return response.Attributes is { Count: > 0 } ? UnfollowStreamerResult.Unfollowed : UnfollowStreamerResult.NotFollowing;
    }
}
