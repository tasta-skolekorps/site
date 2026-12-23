# Stops unless the Azure CLI is on the expected subscription. Expected values come
# from local environment variables, never from the repo.
$ErrorActionPreference = 'Stop'

$a = az account show -o json | ConvertFrom-Json
if (-not $a -or -not $env:AZURE_SUBSCRIPTION_ID -or -not $env:AZURE_TENANT_ID -or
    $a.id -ne $env:AZURE_SUBSCRIPTION_ID -or $a.tenantId -ne $env:AZURE_TENANT_ID) {
    throw 'Not the expected Azure subscription. Stopping.'
}
