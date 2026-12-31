# AGENTS.md

Guidelines for AI coding agents working in this repository.
Humans: see [README.md](README.md).

## Project context

Telegram alerts when your favorite Twitch streamers go live, with Twitch EventSub webhooks on AWS serverless.

| Path                | What                 | Stack    |
| ------------------- | -------------------- | -------- |
| `apps/bot`          | Backend Bot          | .NET     |
| `docs/architecture` | Data model and flows | Markdown |
| `docs/adr`          | Decision records     | Markdown |
| `docs/runbooks`     | Manual procedures    | Markdown |

## Before you start

1. Read the README of the area you are changing.
2. Read `docs/architecture/overview.md` for the data model and flows.
3. Check `docs/adr` for decisions related to your change.

## Ground rules

- **Language:** all code, comments, docs, commit messages and PR descriptions in English.
- **No language tooling at the root:** each app keeps its own tooling and config files in its own folder.
- **Secrets:** never commit secrets.
- **Dependencies:** do not add new packages without a clear reason stated in the PR.
- **Decisions:** a new pattern gets an ADR in `docs/adr`.
- **Runbooks:** a manual procedure gets a runbook in `docs/runbooks`.

## Do not

- Change real infrastructure (deploy, apply, destroy, import). A human does it locally.
- Push directly to `main`, force-push, or rewrite history.
- Edit workflows in `.github/workflows` unless the task is about CI/CD.
- Edit accepted ADRs. Supersede them with a new ADR instead.

## Verifying changes

Run the checks in the README of each area you changed.

## Conventions

- Commits: [Conventional Commits](https://www.conventionalcommits.org) with the area as scope, e.g. `docs(adr): add first decision`.
- Branches: `<type>/<short-description>`, e.g. `docs/update-readme`.
- Docs: update the relevant README when behavior, commands or configuration change.
