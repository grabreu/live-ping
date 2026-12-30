# Set up the infrastructure

> **Status:** draft

Once, to take the project from nothing to a deployable bot on AWS. PowerShell, with `aws` and `gh` logged in, from the repository root. The GitHub environment `prd` must already exist.

## Steps

### GitHub as an identity provider

1. Once per AWS account. Skip it if the provider already exists:

   ```powershell
   aws iam create-open-id-connect-provider --url https://token.actions.githubusercontent.com --client-id-list sts.amazonaws.com
   ```

### Function

2. Create the execution role, which only writes logs:

   ```powershell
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
   aws iam create-role --role-name live-ping-greeting-role --assume-role-policy-document "file://$env:TEMP\lambda-trust.json"
   aws iam attach-role-policy --role-name live-ping-greeting-role --policy-arn arn:aws:iam::aws:policy/service-role/AWSLambdaBasicExecutionRole
   ```

3. Package the code and create the function:

   ```powershell
   $account = aws sts get-caller-identity --query Account --output text
   Push-Location apps/bot
   dotnet tool restore
   dotnet lambda package --project-location src/LivePing.Bot --configuration Release --function-architecture x86_64 --output-package "$env:TEMP\lambda.zip"
   Pop-Location
   aws lambda create-function --function-name live-ping-greeting --region us-east-2 --runtime dotnet10 --architectures x86_64 --memory-size 512 --timeout 15 --handler LivePing.Bot::LivePing.Bot.Functions.GreetingFunction::FunctionHandler --role "arn:aws:iam::${account}:role/live-ping-greeting-role" --zip-file "fileb://$env:TEMP\lambda.zip"
   ```

### Deploy role

4. Create the role that only the `prd` environment of this repository can assume:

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

5. Let it update the function code and tag the function with the deployed commit. Add the ARN of each new function to `Resource`:

   ```powershell
   $account = aws sts get-caller-identity --query Account --output text
   @"
   {
     "Version": "2012-10-17",
     "Statement": [
       {
         "Effect": "Allow",
         "Action": ["lambda:UpdateFunctionCode", "lambda:TagResource"],
         "Resource": "arn:aws:lambda:us-east-2:${account}:function:live-ping-greeting"
       }
     ]
   }
   "@ | Set-Content -Path "$env:TEMP\deploy-policy.json" -Encoding ascii
   aws iam put-role-policy --role-name live-ping-deploy-role --policy-name update-function-code --policy-document "file://$env:TEMP\deploy-policy.json"
   ```

### Deploy secret

6. Before the first deploy, set the role the deploy job assumes, in the `prd` environment of the repository:

   ```powershell
   gh secret set AWS_ROLE_ARN --env prd --body (aws iam get-role --role-name live-ping-deploy-role --query Role.Arn --output text)
   ```
