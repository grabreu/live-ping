# Set up the infrastructure

> **Status:** draft

Once, to take the project from nothing to a deployable bot on AWS. PowerShell, with the .NET 10 SDK installed and `aws` and `gh` logged in, from the repository root. The GitHub environment `prd` must already exist.

## Steps

### GitHub as an identity provider

1. Once per AWS account. Skip it if the provider already exists:

   ```powershell
   aws iam create-open-id-connect-provider --url https://token.actions.githubusercontent.com --client-id-list sts.amazonaws.com
   ```

### Telegram bot

2. In [@BotFather](https://t.me/BotFather), create the bot with `/newbot` (username `grabreu_liveping_bot`), then set its texts with `/setabouttext` and `/setdescription`. Keep the token out of the repository.

   Send `/setcommands`, pick the bot and paste the command list, shown in the Telegram menu:

   ```text
   twitch - Avisar quando um canal da Twitch entrar ao vivo
   help - Ver os comandos
   ```

3. Create the webhook secret, a random value that only AWS and Telegram know:

   ```powershell
   $bytes = New-Object byte[] 32; [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
   $secret = -join ($bytes | ForEach-Object { $_.ToString("x2") })
   aws ssm put-parameter --name /live-ping/telegram/webhook-secret --type SecureString --value $secret --region us-east-2
   ```

4. Store the bot token:

   ```powershell
   $token = Read-Host "Bot token"
   aws ssm put-parameter --name /live-ping/telegram/bot-token --type SecureString --value $token --region us-east-2
   ```

5. Create the Twitch webhook secret, which signs every call from Twitch:

   ```powershell
   $bytes = New-Object byte[] 32; [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
   $secret = -join ($bytes | ForEach-Object { $_.ToString("x2") })
   aws ssm put-parameter --name /live-ping/twitch/webhook-secret --type SecureString --value $secret --region us-east-2
   ```

### Subscriptions table

6. Create the table of who follows which channel: partition key `streamer`, sort key `chatId`. It uses provisioned capacity, which the [free tier](https://aws.amazon.com/dynamodb/pricing/provisioned) covers up to 25 read and 25 write units:

   ```powershell
   aws dynamodb create-table --table-name live-ping-subscriptions --attribute-definitions AttributeName=streamer,AttributeType=S AttributeName=chatId,AttributeType=N --key-schema AttributeName=streamer,KeyType=HASH AttributeName=chatId,KeyType=RANGE --billing-mode PROVISIONED --provisioned-throughput ReadCapacityUnits=5,WriteCapacityUnits=5 --region us-east-2
   ```

### Telegram function

7. Create the execution role, which writes logs, reads those parameters and reads and writes the table:

   ```powershell
   $account = aws sts get-caller-identity --query Account --output text
   @'
   {
     "Version": "2012-10-17",
     "Statement": [
       {
         "Effect": "Allow",
         "Principal": { "Service": "lambda.amazonaws.com" },
         "Action": "sts:AssumeRole"
       }
     ]
   }
   '@ | Set-Content -Path "$env:TEMP\lambda-trust.json" -Encoding ascii
   aws iam create-role --role-name live-ping-telegram-role --assume-role-policy-document "file://$env:TEMP\lambda-trust.json"
   aws iam attach-role-policy --role-name live-ping-telegram-role --policy-arn arn:aws:iam::aws:policy/service-role/AWSLambdaBasicExecutionRole
   @"
   {
     "Version": "2012-10-17",
     "Statement": [
       {
         "Effect": "Allow",
         "Action": "ssm:GetParameter",
         "Resource": [
           "arn:aws:ssm:us-east-2:${account}:parameter/live-ping/telegram/webhook-secret",
           "arn:aws:ssm:us-east-2:${account}:parameter/live-ping/telegram/bot-token"
         ]
       }
     ]
   }
   "@ | Set-Content -Path "$env:TEMP\telegram-policy.json" -Encoding ascii
   aws iam put-role-policy --role-name live-ping-telegram-role --policy-name read-telegram-secrets --policy-document "file://$env:TEMP\telegram-policy.json"
   @"
   {
     "Version": "2012-10-17",
     "Statement": [
       {
         "Effect": "Allow",
         "Action": ["dynamodb:PutItem", "dynamodb:Query"],
         "Resource": "arn:aws:dynamodb:us-east-2:${account}:table/live-ping-subscriptions"
       }
     ]
   }
   "@ | Set-Content -Path "$env:TEMP\subscriptions-policy.json" -Encoding ascii
   aws iam put-role-policy --role-name live-ping-telegram-role --policy-name write-subscriptions --policy-document "file://$env:TEMP\subscriptions-policy.json"
   ```

8. Package the code and create the function. A new role can take a few seconds to be accepted; run it again if it fails for that reason:

   ```powershell
   $account = aws sts get-caller-identity --query Account --output text
   Push-Location apps/bot
   dotnet tool restore
   dotnet lambda package --project-location src/LivePing.Bot --configuration Release --function-architecture x86_64 --output-package "$env:TEMP\lambda.zip"
   Pop-Location
   aws lambda create-function --function-name live-ping-telegram --region us-east-2 --runtime dotnet10 --architectures x86_64 --memory-size 512 --timeout 15 --handler LivePing.Bot::LivePing.Bot.Functions.TelegramWebhookFunction::Handle --role "arn:aws:iam::${account}:role/live-ping-telegram-role" --zip-file "fileb://$env:TEMP\lambda.zip"
   ```

### Twitch function

9. Create the execution role, which writes logs, reads the Twitch secret and the bot token, and reads the table. It reuses the trust file of step 7:

   ```powershell
   $account = aws sts get-caller-identity --query Account --output text
   aws iam create-role --role-name live-ping-twitch-role --assume-role-policy-document "file://$env:TEMP\lambda-trust.json"
   aws iam attach-role-policy --role-name live-ping-twitch-role --policy-arn arn:aws:iam::aws:policy/service-role/AWSLambdaBasicExecutionRole
   @"
   {
     "Version": "2012-10-17",
     "Statement": [
       {
         "Effect": "Allow",
         "Action": "ssm:GetParameter",
         "Resource": [
           "arn:aws:ssm:us-east-2:${account}:parameter/live-ping/twitch/webhook-secret",
           "arn:aws:ssm:us-east-2:${account}:parameter/live-ping/telegram/bot-token"
         ]
       },
       {
         "Effect": "Allow",
         "Action": "dynamodb:Query",
         "Resource": "arn:aws:dynamodb:us-east-2:${account}:table/live-ping-subscriptions"
       }
     ]
   }
   "@ | Set-Content -Path "$env:TEMP\twitch-policy.json" -Encoding ascii
   aws iam put-role-policy --role-name live-ping-twitch-role --policy-name notify-subscribers --policy-document "file://$env:TEMP\twitch-policy.json"
   ```

10. Create the function with the package of step 8:

   ```powershell
   $account = aws sts get-caller-identity --query Account --output text
   aws lambda create-function --function-name live-ping-twitch --region us-east-2 --runtime dotnet10 --architectures x86_64 --memory-size 512 --timeout 15 --handler LivePing.Bot::LivePing.Bot.Functions.TwitchWebhookFunction::Handle --role "arn:aws:iam::${account}:role/live-ping-twitch-role" --zip-file "fileb://$env:TEMP\lambda.zip"
   ```

### API Gateway

11. Create the HTTP API with the `POST /telegram` and `POST /twitch` routes and let it invoke each function. The last command prints the webhook URLs:

   ```powershell
   $account = aws sts get-caller-identity --query Account --output text
   $api = aws apigatewayv2 create-api --name live-ping --protocol-type HTTP --region us-east-2 --query ApiId --output text
   $integration = aws apigatewayv2 create-integration --api-id $api --integration-type AWS_PROXY --integration-uri "arn:aws:lambda:us-east-2:${account}:function:live-ping-telegram" --payload-format-version 2.0 --region us-east-2 --query IntegrationId --output text
   aws apigatewayv2 create-route --api-id $api --route-key "POST /telegram" --target "integrations/$integration" --region us-east-2
   aws apigatewayv2 create-stage --api-id $api --stage-name '$default' --auto-deploy --region us-east-2
   aws lambda add-permission --function-name live-ping-telegram --statement-id apigateway-telegram --action lambda:InvokeFunction --principal apigateway.amazonaws.com --source-arn "arn:aws:execute-api:us-east-2:${account}:${api}/*/*/telegram" --region us-east-2
   $integration = aws apigatewayv2 create-integration --api-id $api --integration-type AWS_PROXY --integration-uri "arn:aws:lambda:us-east-2:${account}:function:live-ping-twitch" --payload-format-version 2.0 --region us-east-2 --query IntegrationId --output text
   aws apigatewayv2 create-route --api-id $api --route-key "POST /twitch" --target "integrations/$integration" --region us-east-2
   aws lambda add-permission --function-name live-ping-twitch --statement-id apigateway-twitch --action lambda:InvokeFunction --principal apigateway.amazonaws.com --source-arn "arn:aws:execute-api:us-east-2:${account}:${api}/*/*/twitch" --region us-east-2
   "https://$api.execute-api.us-east-2.amazonaws.com/telegram"
   "https://$api.execute-api.us-east-2.amazonaws.com/twitch"
   ```

### Deploy role

12. Create the role that only the `prd` environment of this repository can assume:

   ```powershell
   $account = aws sts get-caller-identity --query Account --output text
   @"
   {
     "Version": "2012-10-17",
     "Statement": [
       {
         "Effect": "Allow",
         "Principal": { "Federated": "arn:aws:iam::${account}:oidc-provider/token.actions.githubusercontent.com" },
         "Action": "sts:AssumeRoleWithWebIdentity",
         "Condition": {
           "StringEquals": {
             "token.actions.githubusercontent.com:aud": "sts.amazonaws.com",
             "token.actions.githubusercontent.com:sub": "repo:grabreu@314079170/live-ping@1517257679:environment:prd"
           }
         }
       }
     ]
   }
   "@ | Set-Content -Path "$env:TEMP\deploy-trust.json" -Encoding ascii
   aws iam create-role --role-name live-ping-deploy-role --assume-role-policy-document "file://$env:TEMP\deploy-trust.json"
   ```

13. Let it update the function code and tag the function with the deployed commit. Add the ARN of each new function to `Resource`:

   ```powershell
   $account = aws sts get-caller-identity --query Account --output text
   @"
   {
     "Version": "2012-10-17",
     "Statement": [
       {
         "Effect": "Allow",
         "Action": ["lambda:UpdateFunctionCode", "lambda:TagResource"],
         "Resource": [
           "arn:aws:lambda:us-east-2:${account}:function:live-ping-telegram",
           "arn:aws:lambda:us-east-2:${account}:function:live-ping-twitch"
         ]
       }
     ]
   }
   "@ | Set-Content -Path "$env:TEMP\deploy-policy.json" -Encoding ascii
   aws iam put-role-policy --role-name live-ping-deploy-role --policy-name update-function-code --policy-document "file://$env:TEMP\deploy-policy.json"
   ```

### Deploy secret

14. Before the first deploy, set the role the deploy job assumes, in the `prd` environment of the repository:

   ```powershell
   gh secret set AWS_ROLE_ARN --env prd --body (aws iam get-role --role-name live-ping-deploy-role --query Role.Arn --output text)
   ```

### Webhook

15. Register the Telegram webhook URL of step 11. Run it again only if the URL or the secret changes. The secret is sent back on every call in the `X-Telegram-Bot-Api-Secret-Token` header (1 to 256 characters: `A-Z`, `a-z`, `0-9`, `_`, `-`):

   ```powershell
   $token = Read-Host "Bot token"
   $url = Read-Host "Webhook URL"
   $secret = aws ssm get-parameter --name /live-ping/telegram/webhook-secret --with-decryption --region us-east-2 --query Parameter.Value --output text
   Invoke-RestMethod -Method Post -Uri "https://api.telegram.org/bot$token/setWebhook" -Body @{ url = $url; secret_token = $secret }
   ```
