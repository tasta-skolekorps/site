# Stops unless the Azure CLI's active subscription and tenant are the expected ones.
# Expected values come from environment variables, never from the repo.
$ErrorActionPreference = 'Stop'

$account = az account show -o json | ConvertFrom-Json
if (-not $account -or -not $env:AZURE_SUBSCRIPTION_ID -or -not $env:AZURE_TENANT_ID -or
    $account.id -ne $env:AZURE_SUBSCRIPTION_ID -or $account.tenantId -ne $env:AZURE_TENANT_ID) {
    throw 'Not the expected Azure subscription. Stopping.'
}
Write-Host 'Azure subscription and tenant are the expected ones.'
