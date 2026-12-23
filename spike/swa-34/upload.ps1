param([string]$ResourceGroup = 'rg-tsk-site-spike34')
$ErrorActionPreference = 'Stop'
& "$PSScriptRoot\Assert-AzureSubscription.ps1"

$name = az staticwebapp list -g $ResourceGroup --subscription $env:AZURE_SUBSCRIPTION_ID --query '[0].name' -o tsv
if (-not $name) { throw 'No static web app in the resource group.' }

Push-Location "$PSScriptRoot\web"
try {
    npm install --no-fund --no-audit
    if ($LASTEXITCODE) { throw 'npm install failed' }
    npm run build
    if ($LASTEXITCODE) { throw 'vite build failed' }

    # Passed through the environment so the token never appears on a command line or in output.
    $env:SWA_CLI_DEPLOYMENT_TOKEN = az staticwebapp secrets list -n $name -g $ResourceGroup `
        --subscription $env:AZURE_SUBSCRIPTION_ID --query properties.apiKey -o tsv
    if (-not $env:SWA_CLI_DEPLOYMENT_TOKEN) { throw 'No deployment token.' }

    npx --yes '@azure/static-web-apps-cli@2' deploy ./dist --env production
    if ($LASTEXITCODE) { throw 'swa deploy failed' }
}
finally {
    Remove-Item Env:SWA_CLI_DEPLOYMENT_TOKEN -ErrorAction SilentlyContinue
    Pop-Location
}
