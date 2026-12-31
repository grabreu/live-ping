using System.Globalization;
using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using LivePing.Bot.Infrastructure.Streaming;
using LivePing.Bot.Infrastructure.Telegram;
using Mediator;

namespace LivePing.Bot.Features;

public sealed record NotifyStreamerLiveCommand(StreamingPlatform Platform, string StreamerId, string StreamerName, string Url) : ICommand;

public sealed class NotifyStreamerLiveHandler(IAmazonDynamoDB dynamoDb, ITelegramSender telegramSender)
    : ICommandHandler<NotifyStreamerLiveCommand>
{
    public async ValueTask<Unit> Handle(NotifyStreamerLiveCommand command, CancellationToken cancellationToken)
    {
        var text = $"{command.StreamerName} entrou ao vivo! {command.Url}";

        var request = new QueryRequest
        {
            TableName = "live-ping-follows",
            KeyConditionExpression = "streamer = :streamer",
            ExpressionAttributeValues = new() { [":streamer"] = new($"{command.Platform}#{command.StreamerId}") }
        };

        await foreach (var page in dynamoDb.Paginators.Query(request).Responses.WithCancellation(cancellationToken))
        {
            foreach (var item in page.Items ?? [])
            {
                var chatId = long.Parse(item["chatId"].N, CultureInfo.InvariantCulture);

                await NotifyChatAsync(chatId, text, cancellationToken);
            }
        }

        return Unit.Value;
    }

    private async Task NotifyChatAsync(long chatId, string text, CancellationToken cancellationToken)
    {
        try
        {
            await telegramSender.SendAsync(chatId, text, cancellationToken);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            Console.WriteLine($"Could not notify chat {chatId}: {exception.Message}");
        }
    }
}
