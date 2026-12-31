# Architecture

## Behavior

- **Follow:** `/twitch @streamer start` makes the chat follow a streamer. Following the same streamer twice changes nothing.
- **Unfollow:** `/twitch @streamer stop` deletes the follow. The Twitch subscription stays, even without followers.
- **One subscription per streamer:** the bot subscribes on Twitch once, and every chat that follows the streamer shares it.
- **Alert:** when the stream starts, each chat that follows the streamer gets a message with a link to the channel. A chat that cannot be reached does not stop the others, and its alert is not sent again.
- **Commands:** `/start` and `/help` reply with the list of commands. Unknown commands are ignored.
- **Access:** both webhooks are public, and each call must carry the Telegram secret or a valid Twitch signature.

The structure of the code is in [ADR 0003](../adr/0003-single-project-with-vertical-slices.md).

## Data Model

A follow is one item in the `live-ping-follows` table.

| Attribute  | Key           | Example      |
| ---------- | ------------- | ------------ |
| `streamer` | Partition key | `Twitch#123` |
| `chatId`   | Sort key      | `42`         |
| `name`     |               | `Streamer`   |

The key uses the id of the streamer on the platform, since the name can change.

## Follow Flow

The subscription comes before the save, so a saved follow always had its subscription accepted by Twitch.

```mermaid
sequenceDiagram
    participant Telegram
    participant Bot
    participant Twitch
    participant DB as DynamoDB

    Telegram->>Bot: /twitch @streamer start
    Bot->>Twitch: find the streamer
    alt not found
        Bot->>Telegram: channel not found
    else found
        Bot->>Twitch: subscribe to stream.online
        Bot->>DB: save the follow
        Bot->>Telegram: confirmation
    end
```

Twitch confirms a new subscription with a separate call: it sends a challenge to the webhook, and the bot returns its value.

## Alert Flow

```mermaid
sequenceDiagram
    participant Twitch
    participant Bot
    participant DB as DynamoDB
    participant Telegram

    Twitch->>Bot: stream.online
    Bot->>DB: chats that follow the streamer
    loop each chat
        Bot->>Telegram: alert with the link
    end
    Bot-->>Twitch: 204 No Content
```

Twitch gets the answer only after all the alerts are sent.
