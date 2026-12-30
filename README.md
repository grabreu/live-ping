# Live Ping

[![Bot Pipeline](https://github.com/grabreu/live-ping/actions/workflows/bot.yml/badge.svg?branch=main)](https://github.com/grabreu/live-ping/actions/workflows/bot.yml)
[![License](https://img.shields.io/github/license/grabreu/live-ping)](LICENSE)

Telegram alerts when your favorite Twitch streamers go live, with Twitch EventSub webhooks on AWS serverless.

Docs: [`adr`](docs/adr), [`runbooks`](docs/runbooks).

## Architecture

```mermaid
flowchart LR
  user((User)) <--> telegram[Telegram]
  telegram -->|webhook| gateway[API Gateway]
  gateway --> bot[Telegram webhook<br/>.NET<br/>AWS Lambda]
  bot -->|reply| telegram
  bot -->|secrets| ssm[(SSM Parameter Store)]
  bot -->|subscriptions| dynamodb[(DynamoDB)]
  ci[GitHub Actions] -->|OIDC, zip| bot
```

| Component | Stack     | Path                   |
| --------- | --------- | ---------------------- |
| Bot       | .NET      | [`apps/bot`](apps/bot) |

## License

Licensed under the [MIT License](LICENSE).
