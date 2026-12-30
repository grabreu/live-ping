using LivePing.Subscriptions.Contracts.Events;
using Mediator;
using Telegram.Bot.Exceptions;

namespace LivePing.Telegram.Integrations;

public sealed class FollowedStreamerWentLiveHandler(ITelegramMessageSender messageSender) : INotificationHandler<FollowedStreamerWentLiveEvent>
{
    public async ValueTask Handle(FollowedStreamerWentLiveEvent notification, CancellationToken cancellationToken)
    {
        var text = $"{notification.Streamer} entrou ao vivo! https://www.twitch.tv/{notification.Streamer}";

        try
        {
            await messageSender.SendTextAsync(notification.ChatId, text, cancellationToken);
        }
        catch (ApiRequestException exception)
        {
            // One chat that cannot be reached must not stop the others, nor make Twitch send the event again.
            Console.WriteLine($"Could not notify chat {notification.ChatId}: {exception.Message}");
        }
    }
}
