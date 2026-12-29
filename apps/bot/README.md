# Bot

Requires the .NET 10 SDK. Run the commands from `apps/bot`.

## Commands

```powershell
# once
dotnet tool restore

# checks
dotnet format --verify-no-changes
dotnet build
dotnet test

# update packages without major bumps
dotnet outdated -u -vl Major
```

## Deploy

A merge to `main` packages the Lambda as a zip and uploads it as a workflow artifact. The deploy to AWS is not built yet.
