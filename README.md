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
  twitch[Twitch] -->|EventSub webhook| gateway
  gateway --> commands[Telegram webhook<br/>.NET<br/>AWS Lambda]
  gateway --> events[Twitch webhook<br/>.NET<br/>AWS Lambda]
  commands -->|reply| telegram
  events -->|alert| telegram
  commands -->|create subscription| twitch
  commands -->|save follow| dynamodb[(DynamoDB)]
  events -->|find followers| dynamodb
  commands & events -->|parameters| ssm[(SSM Parameter Store)]
  ci[GitHub Actions] -->|OIDC, zip| commands & events
```

| Component | Stack     | Path                   |
| --------- | --------- | ---------------------- |
| Bot       | .NET      | [`apps/bot`](apps/bot) |

## License

Licensed under the [MIT License](LICENSE).
