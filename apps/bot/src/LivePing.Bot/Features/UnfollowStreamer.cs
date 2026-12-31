using System.Globalization;
using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using LivePing.Bot.Infrastructure.Twitch;
using Mediator;

namespace LivePing.Bot.Features;

public enum UnfollowStreamerResult
{
    Unfollowed,
    NotFollowing,
    NotFound
}

public sealed record UnfollowStreamerCommand(long ChatId, string StreamerName) : ICommand<UnfollowStreamerResult>;

public sealed class UnfollowStreamerHandler(ITwitchClient twitchClient, IAmazonDynamoDB dynamoDb)
    : ICommandHandler<UnfollowStreamerCommand, UnfollowStreamerResult>
{
    public async ValueTask<UnfollowStreamerResult> Handle(UnfollowStreamerCommand command, CancellationToken cancellationToken)
    {
        var streamer = await twitchClient.FindUserAsync(command.StreamerName, cancellationToken);

        if (streamer is null)
        {
            return UnfollowStreamerResult.NotFound;
        }

        var request = new DeleteItemRequest
        {
            TableName = "live-ping-follows",
            Key = new()
            {
                ["streamer"] = new($"Twitch#{streamer.Id}"),
                ["chatId"] = new() { N = command.ChatId.ToString(CultureInfo.InvariantCulture) }
            },
            ReturnValues = ReturnValue.ALL_OLD
        };

        var response = await dynamoDb.DeleteItemAsync(request, cancellationToken);

        return response.Attributes is { Count: > 0 } ? UnfollowStreamerResult.Unfollowed : UnfollowStreamerResult.NotFollowing;
    }
}
