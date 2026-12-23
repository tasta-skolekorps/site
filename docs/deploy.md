# Deploy

A merge to `main` deploys to production through [`.github/workflows/deploy.yml`](../.github/workflows/deploy.yml). It can also be started by hand with **Run workflow** on `main`. There is no approval step ([ADR-0012](adr/0012-ci-cd-github-actions.md)).

```text
test                         dotnet test, npm test (no Azure access)
deploy (production)
  OIDC login → guard         stops on any other subscription or tenant
  aspire deploy              API image to the shared registry, ACA, Storage, SWA
  wait for the new revision
  find the Static Web App
web                          npm ci, build, upload artifact (no Azure access, no secrets)
publish (production)
  install the SWA CLI        locked in .github/swa-cli, no install scripts
  download artifact
  OIDC login → guard
  fetch SWA token → az logout → upload to SWA
  smoke test                 API /health = 200, frontend serves this commit
  job summary                API URL, frontend URL, image tag, commit
smoke                        front page and login page load in Chromium (no Azure access, no secrets)
```

Frontend dependencies are third-party code, so the build runs in a job that cannot reach Azure. The SWA CLI must run in `publish`; it starts after `az logout` and without the variables that request OIDC tokens. This limits exposure but is no hard boundary within a job, so keep its lockfile reviewed. The CLI also downloads Microsoft's upload binary at run time; it checks the checksum, but the version is not locked.

This repository and its logs are public. Never write a subscription, tenant or client ID, an account name, a mail address or a secret into the repo, an issue or a log.

## Azure resources

| Resource | Where | Created by |
|---|---|---|
| Resource group `rg-tsk-site-prod` | `norwayeast` | Setup, once |
| Container Apps environment, API `api` (0–1 replicas during development, 1 from go-live), Log Analytics, Storage, identities `env-mi` and `api-identity` | `rg-tsk-site-prod`, `norwayeast` | `aspire deploy` |
| Static Web App (Free) | `rg-tsk-site-prod`, `westeurope` (not offered in `norwayeast`) | `aspire deploy` |
| Deploy identity `id-github-tsk-site` | `rg-common`, `norwayeast` | Setup, once |
| Registry `leifssharedacr`, repository `tsk-site-api` | `rg-common`, shared with other apps | Exists already |

Never run `aspire destroy`: it deletes a whole resource group, and `rg-common` holds the registry other apps use.

## GitHub environment `production`

Limited to `main`, with no required reviewers. Account names are not kept here: the workflow masks them after signing in.

| Name | Kind | Value |
|---|---|---|
| `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID` | secret | Not passwords; stored as secrets so GitHub masks them in logs |
| `MEMBER_PASSWORD`, `ADMIN_PASSWORD` | secret | Set by the site owner only; must differ |
| `AZURE_LOCATION` | variable | `norwayeast` |
| `AZURE_RESOURCE_GROUP` | variable | `rg-tsk-site-prod` |
| `REGISTRY_NAME`, `REGISTRY_RESOURCE_GROUP` | variable | `leifssharedacr`, `rg-common` |
| `SWA_LOCATION` | variable | `westeurope` |
| `FRONTEND_ORIGINS` | variable | Comma-separated origins without paths. Set to the Static Web App's address after the first deploy |
| `API_BASE_URL`, `FRONTEND_BASE_URL` | variable, optional | Unset: the default Azure hostnames. Set when custom domains are in place |

## First-time setup

Run by someone who is Owner of the subscription. Set `AZURE_SUBSCRIPTION_ID` and `AZURE_TENANT_ID` in your shell, then check them:

```powershell
./scripts/Assert-AzureSubscription.ps1
```

Pass `--subscription` on every `az` command.

```powershell
$sub = $env:AZURE_SUBSCRIPTION_ID

az group create -n rg-tsk-site-prod -l norwayeast --subscription $sub
az identity create -n id-github-tsk-site -g rg-common -l norwayeast --subscription $sub
az identity federated-credential create -n github-production --identity-name id-github-tsk-site `
    -g rg-common --subscription $sub `
    --issuer https://token.actions.githubusercontent.com `
    --subject 'repo:tasta-skolekorps@334118641/site@1499733147:environment:production' `
    --audiences api://AzureADTokenExchange
```

The subject must contain the numeric organisation and repository IDs. The custom role *Resource Group Deployment Operator* (`Microsoft.Resources/deployments/*` and `Microsoft.Resources/subscriptions/resourceGroups/read`) already exists in this subscription; create it first in a new one.

Role assignments for the identity's principal ID, each with `--assignee-object-id <principal> --assignee-principal-type ServicePrincipal`:

| Scope | Role | Condition |
|---|---|---|
| `rg-tsk-site-prod` | Contributor | – |
| `rg-tsk-site-prod` | Role Based Access Control Administrator | Storage Table Data Contributor, Storage Blob Data Contributor and Storage Blob Delegator, to service principals |
| `leifssharedacr` | AcrPush | – |
| `leifssharedacr` | Role Based Access Control Administrator | AcrPull, to service principals |
| `rg-common` | Resource Group Deployment Operator | – |

A condition (`--condition-version 2.0`) has this form, with the allowed role definition IDs in both `{…}`:

```text
((!(ActionMatches{'Microsoft.Authorization/roleAssignments/write'})) OR (@Request[Microsoft.Authorization/roleAssignments:RoleDefinitionId] ForAnyOfAnyValues:GuidEquals {<ids>} AND @Request[Microsoft.Authorization/roleAssignments:PrincipalType] ForAnyOfAnyValues:StringEqualsIgnoreCase {'ServicePrincipal'})) AND ((!(ActionMatches{'Microsoft.Authorization/roleAssignments/delete'})) OR (@Resource[Microsoft.Authorization/roleAssignments:RoleDefinitionId] ForAnyOfAnyValues:GuidEquals {<ids>}))
```

On Windows, `az.cmd` garbles this text. Call the CLI's own `python.exe -IBm azure.cli` instead.

AcrPush covers every repository in the shared registry, so this identity could overwrite another app's image. It is used by this site only. If the registry is ever switched to repository permissions (ABAC), AcrPush and AcrPull stop working.

Two more accepted risks: the condition on the registry role limits which role can be removed, not whose, so this identity could delete any app's AcrPull assignment there; and *Resource Group Deployment Operator* on `rg-common` lets it read or cancel other deployments in that group.

Then create the environment, limited to `main`, and enter the values above. Pipe IDs into `gh secret set <name> --env production` so they never appear on a command line.

**Budget alert:** `tsk-site-monthly-credit` covers the whole subscription, because everything in it shares the monthly credit. It mails the owner at 50 % and 80 % of actual cost (**Cost Management > Budgets** in the portal). It only warns, and cost data can be a day old.

## Rollback

Prefer reverting the pull request: the merge deploys the previous code, API and frontend together.

To bring back an earlier API image at once, start a new revision from it. Configuration and secrets stay as they are:

```powershell
az acr repository show-tags -n leifssharedacr --repository tsk-site-api --orderby time_desc --subscription $sub
az containerapp update -n api -g rg-tsk-site-prod --subscription $sub `
    --image leifssharedacr.azurecr.io/tsk-site-api:<tag>
```

The next deploy replaces it, so revert the faulty change too.

## Rotate a password

Set the new value in environment `production` (`gh secret set MEMBER_PASSWORD --env production` asks for it), then run the Deploy workflow. Everyone with that role is logged out.

## Export and restore data

Storage holds only blobs for now (the login keys, container `dataprotection`); account keys are turned off. Table export must be added here before real content is stored in tables.

Copying needs a data role, which Owner does not include. Give yourself *Storage Blob Data Contributor* on the storage account for the job, and remove it afterwards.

```powershell
$account = az storage account list -g rg-tsk-site-prod --subscription $sub --query '[0].name' -o tsv
# Outside the repo, which is public. download-batch needs an existing directory.
$export = Join-Path $HOME 'tsk-site-export\dataprotection'
New-Item -ItemType Directory -Force $export | Out-Null

# Export
az storage blob download-batch --account-name $account --auth-mode login --subscription $sub `
    -s dataprotection -d $export

# Restore
az storage blob upload-batch --account-name $account --auth-mode login --subscription $sub `
    -d dataprotection -s $export --overwrite
```

The export contains the keys that sign login cookies. Keep it out of the repo and off shared or synced drives, and delete it when done (`Remove-Item -Recurse $HOME\tsk-site-export`). Losing the keys only logs everyone out.

## Move to another subscription

The subscription is a Visual Studio subscription with a monthly credit, in an employer's tenant ([ADR-0006](adr/0006-hosting-aca-and-swa.md#consequences)). Export data while it still works: at the spending limit storage becomes read-only, and a closed subscription may give no access.

1. Choose the new subscription and set the expected values for the guard.
2. Create the resource group, identity and roles as above, and a registry if the shared one cannot be reached.
3. Change the values in environment `production`.
4. Deploy.
5. Copy blobs and tables.
6. Test on the default hostnames.
7. Change the DNS records and certificates.
8. Delete the old resources.
