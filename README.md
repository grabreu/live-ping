# Live Ping

[![Bot Pipeline](https://github.com/grabreu/live-ping/actions/workflows/bot.yml/badge.svg?branch=main)](https://github.com/grabreu/live-ping/actions/workflows/bot.yml)
[![License](https://img.shields.io/github/license/grabreu/live-ping)](LICENSE)

Telegram alerts when your favorite Twitch streamers go live, with Twitch EventSub webhooks on AWS serverless.

Docs: [`adr`](docs/adr), [`architecture`](docs/architecture), [`runbooks`](docs/runbooks).

## Architecture

```mermaid
flowchart LR
  twitch[Twitch] -->|live| bot[Bot<br/>AWS Lambda] -->|alert| telegram[Telegram]
  bot --- dynamodb[(DynamoDB)]
```

| Component | Stack     | Path                   |
| --------- | --------- | ---------------------- |
| Bot       | .NET      | [`apps/bot`](apps/bot) |

## License

Licensed under the [MIT License](LICENSE).
