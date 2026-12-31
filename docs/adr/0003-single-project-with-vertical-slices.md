# 0003. Single project with vertical slices

- **Status:** accepted
- **Date:** 2026-12-30

## Context

The bot started as a modular monolith with three modules (Subscriptions, Telegram and Twitch), each with its own projects and contracts. The modules changed together, one event only repeated another for each chat, and none of them had a reason to become a separate service.

Another streaming platform, such as Kick or YouTube, may come later. Telegram stays the only messaging channel.

## Decision

Keep the bot in one project, `LivePing.Bot`, organized by folder:

- `Lambda`: the entry points. They authenticate the request, read it and call a chat command or a feature.
- `Features`: one file per use case, with its command, handler and database access.
- `Infrastructure`: the clients of external services.

```mermaid
flowchart LR
  Lambda --> Features --> Infrastructure
  Lambda -->|parameters, replies| Infrastructure
```

A feature does not call another feature. Streaming platforms sit behind `IStreamingClient`, and the platform is part of the table key. Telegram has no channel abstraction.

## Consequences

A flow is read in one or two files, and there are no contracts to keep in sync.

A new platform adds a client, a webhook and a chat command, without changing the features or the table.

Only folders separate the parts, so nothing in the build stops a wrong dependency.

`IStreamingClient` was designed with only Twitch in hand and may change with the second platform.

Splitting a part into its own project later means moving its folder and defining its contracts then.
