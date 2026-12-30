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

A merge to `main` packages the Lambda as a zip and updates the code of each function in the deploy matrix of [`bot.yml`](../../.github/workflows/bot.yml). Each function has a `commit` tag with the deployed commit. The functions and the deploy role are created by hand on AWS. The role ARN is the `AWS_ROLE_ARN` secret of the `prd` environment.
