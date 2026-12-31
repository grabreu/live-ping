using System.Globalization;
using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using LivePing.Bot.Infrastructure.Twitch;
using Mediator;

namespace LivePing.Bot.Features;

public enum FollowStreamerResult
{
    Followed,
    NotFound
}

public sealed record FollowStreamerCommand(long ChatId, string StreamerName) : ICommand<FollowStreamerResult>;

public sealed class FollowStreamerHandler(ITwitchClient twitchClient, IAmazonDynamoDB dynamoDb)
    : ICommandHandler<FollowStreamerCommand, FollowStreamerResult>
{
    public async ValueTask<FollowStreamerResult> Handle(FollowStreamerCommand command, CancellationToken cancellationToken)
    {
        var streamer = await twitchClient.FindUserAsync(command.StreamerName, cancellationToken);

        if (streamer is null)
        {
            return FollowStreamerResult.NotFound;
        }

        await twitchClient.SubscribeAsync(streamer.Id, cancellationToken);

        var request = new PutItemRequest
        {
            TableName = "live-ping-follows",
            Item = new()
            {
                ["streamer"] = new($"Twitch#{streamer.Id}"),
                ["chatId"] = new() { N = command.ChatId.ToString(CultureInfo.InvariantCulture) },
                ["name"] = new(streamer.DisplayName)
            }
        };

        await dynamoDb.PutItemAsync(request, cancellationToken);

        return FollowStreamerResult.Followed;
    }
}
