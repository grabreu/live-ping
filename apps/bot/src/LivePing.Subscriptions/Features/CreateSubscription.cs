using System.Globalization;
using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using Mediator;

namespace LivePing.Subscriptions.Features;

public sealed record CreateSubscriptionCommand(long ChatId, string Streamer) : ICommand;

public sealed class CreateSubscriptionHandler(IAmazonDynamoDB dynamoDb) : ICommandHandler<CreateSubscriptionCommand>
{
    public async ValueTask<Unit> Handle(CreateSubscriptionCommand command, CancellationToken cancellationToken)
    {
        var request = new PutItemRequest
        {
            TableName = "live-ping-subscriptions",
            Item = new()
            {
                ["streamer"] = new(command.Streamer.ToLowerInvariant()),
                ["chatId"] = new() { N = command.ChatId.ToString(CultureInfo.InvariantCulture) }
            }
        };

        await dynamoDb.PutItemAsync(request, cancellationToken);

        return Unit.Value;
    }
}
