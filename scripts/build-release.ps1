param(
    [string]$OutputRoot
)

$ErrorActionPreference = 'Stop'
$projectRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
if ([string]::IsNullOrWhiteSpace($OutputRoot)) {
    $OutputRoot = Join-Path $projectRoot 'artifacts'
}

$releaseName = 'release-' + (Get-Date -Format 'yyyyMMdd-HHmmss')
$releasePath = Join-Path $OutputRoot $releaseName
$apiPath = Join-Path $releasePath 'api'
$provisionerPath = Join-Path $releasePath 'provisioner'
if (Test-Path -LiteralPath $releasePath) {
    throw "Release directory already exists: $releasePath"
}

Push-Location $projectRoot
try {
    & npm --prefix frontend run build
    if ($LASTEXITCODE -ne 0) { throw 'Frontend build failed.' }

    & dotnet publish backend/ShareCircle.API/ShareCircle.API.csproj --configuration Release --no-restore -m:1 --output $apiPath
    if ($LASTEXITCODE -ne 0) { throw 'API publish failed.' }

    & dotnet publish backend/ShareCircle.DemoProvisioner/ShareCircle.DemoProvisioner.csproj --configuration Release --no-restore -m:1 --output $provisionerPath
    if ($LASTEXITCODE -ne 0) { throw 'Demo provisioner publish failed.' }

    $webRoot = Join-Path $apiPath 'wwwroot'
    New-Item -ItemType Directory -Path $webRoot -Force | Out-Null
    Copy-Item -Path (Join-Path $projectRoot 'frontend/dist/*') -Destination $webRoot -Recurse

    if (!(Test-Path -LiteralPath (Join-Path $webRoot 'index.html')) -or
        !(Test-Path -LiteralPath (Join-Path $provisionerPath 'ShareCircle.DemoProvisioner.dll'))) {
        throw 'Release artifact is incomplete.'
    }
    Write-Output "Release artifact: $releasePath"
}
finally {
    Pop-Location
}
