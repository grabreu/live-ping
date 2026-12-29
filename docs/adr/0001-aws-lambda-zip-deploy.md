# 0001. AWS Lambda deployed from a zip

- **Status:** accepted
- **Date:** 2026-12-29

## Context

Live Ping only runs when Twitch sends an event or a Telegram user sends a command, so nothing needs to stay running between calls. It is the portfolio project on AWS serverless.

The other projects run containers, with images in GHCR. A Lambda container image has to be stored in Amazon ECR instead, which means another registry, a lifecycle policy for old images and a Dockerfile.

## Decision

Run the bot on AWS Lambda: several functions built from the one .NET project in `apps/bot`, each with its own handler, role and trigger.

Package it as a zip, not a container image. The pipeline runs `dotnet lambda package` once and uploads the zip as a workflow artifact. A deploy job downloads it, logs in to AWS with OIDC and runs `aws lambda update-function-code` for each function.

Terraform owns the function configuration (handler, memory, role). The pipeline only replaces the code.

## Consequences

No ECR repository, no Dockerfile and no image build. The pipeline is a package step and a deploy step, different from the container projects.

The commit SHA is only in the artifact name; nothing on AWS records which commit a function runs, unless a version is published with it.

The functions share one zip but are deployed one call each, so they can briefly run different versions during a deploy.

The architecture used to package (`x86_64` or `arm64`) must match the one set on the functions in Terraform.

Moving to a container image later changes the packaging and the Terraform, not the handlers.
