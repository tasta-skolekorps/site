param(
    [string]$ResourceGroup = 'rg-tsk-site-spike34',
    [string]$Location = 'norwayeast',
    [string]$SwaLocation = $Location
)
$ErrorActionPreference = 'Stop'
& "$PSScriptRoot\Assert-AzureSubscription.ps1"

$env:Azure__TenantId = $env:AZURE_TENANT_ID
$env:Azure__SubscriptionId = $env:AZURE_SUBSCRIPTION_ID
$env:Azure__CredentialSource = 'AzureCli'
$env:Azure__ResourceGroup = $ResourceGroup
$env:Azure__Location = $Location
$env:Parameters__swa_location = $SwaLocation

# --clear-cache: cached deployment state overrides Parameters__* and a CI runner has none anyway.
aspire deploy --apphost "$PSScriptRoot\apphost\Spike.AppHost.csproj" --clear-cache --non-interactive
if ($LASTEXITCODE) { throw "aspire deploy failed ($LASTEXITCODE)" }
