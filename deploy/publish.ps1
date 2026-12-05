#Requires -Version 5.1
<#
.SYNOPSIS
    Builds a deployable package of DbScriptManager for the IIS test server.

.DESCRIPTION
    1. Builds the Angular app (Node 24) into DbScriptManager.Api\wwwroot.
    2. Publishes the API with the FolderProfile publish profile (Release, win-x64, framework-dependent).
    3. Writes an idempotent migration script (migrate.sql) that is safe to run on any older version of the database.
    4. Zips the site and the migration script into artifacts\DbScriptManager-<timestamp>.zip.
    Nothing is copied to the server; see docs\DEPLOY.md for the steps there.

.PARAMETER Destination
    Optional folder (e.g. a share on the test server) to copy the zip to.

.PARAMETER SkipTests
    Skip `dotnet test` before publishing.

.EXAMPLE
    .\deploy\publish.ps1
.EXAMPLE
    .\deploy\publish.ps1 -Destination \\<server>\Deploy\DbScriptManager
#>
param(
    [string]$Destination,
    [switch]$SkipTests
)

$ErrorActionPreference = 'Stop'

$Root = Split-Path -Parent $PSScriptRoot
$Artifacts = Join-Path $Root 'artifacts'
$SiteOutput = Join-Path $Artifacts 'publish\DbScriptManager'
$MigrationScript = Join-Path $Artifacts 'publish\migrate.sql'
$ApiProject = Join-Path $Root 'DbScriptManager.Api\DbScriptManager.Api.csproj'
$InfrastructureProject = Join-Path $Root 'DbScriptManager.Infrastructure\DbScriptManager.Infrastructure.csproj'

function Write-Step([string]$Message) { Write-Host "`n>> $Message" -ForegroundColor Cyan }
function Write-Done([string]$Message) { Write-Host "   [OK] $Message" -ForegroundColor Green }

function Invoke-Checked([string]$Description, [scriptblock]$Command) {
    & $Command
    if ($LASTEXITCODE -ne 0) { throw "$Description failed (exit code $LASTEXITCODE)." }
}

function Build-Frontend {
    Write-Step 'Building the Angular app'
    Push-Location (Join-Path $Root 'DbScriptManager.Frontend')
    try {
        Invoke-Checked 'npm ci' { npm ci --no-audit --no-fund }
        Invoke-Checked 'ng build' { npx ng build }
    }
    finally { Pop-Location }
    Write-Done 'Angular build written to DbScriptManager.Api\wwwroot'
}

function Test-Solution {
    Write-Step 'Running the .NET tests'
    Invoke-Checked 'dotnet test' { dotnet test (Join-Path $Root 'DbScriptManager.sln') --nologo -v q }
    Write-Done 'Tests passed'
}

function Publish-Api {
    Write-Step 'Publishing the API'
    if (Test-Path $SiteOutput) { Remove-Item $SiteOutput -Recurse -Force }
    Invoke-Checked 'dotnet publish' { dotnet publish $ApiProject -c Release -p:PublishProfile=FolderProfile -o $SiteOutput --nologo }

    foreach ($required in 'DbScriptManager.Api.dll', 'web.config', 'wwwroot\index.html') {
        if (-not (Test-Path (Join-Path $SiteOutput $required))) { throw "Publish output is missing $required." }
    }
    Write-Done "Site published to $SiteOutput"
}

function Write-MigrationScript {
    Write-Step 'Writing the idempotent migration script'
    Push-Location $Root
    try {
        Invoke-Checked 'dotnet tool restore' { dotnet tool restore }
        Invoke-Checked 'dotnet ef migrations script' {
            dotnet ef migrations script --idempotent --configuration Release `
                --project $InfrastructureProject --startup-project $ApiProject -o $MigrationScript
        }
    }
    finally { Pop-Location }
    Write-Done "Migration script written to $MigrationScript"
}

function New-Package {
    Write-Step 'Creating the zip'
    $zip = Join-Path $Artifacts ("DbScriptManager-{0:yyyyMMdd-HHmm}.zip" -f (Get-Date))
    Compress-Archive -Path $SiteOutput, $MigrationScript -DestinationPath $zip -Force
    Write-Done "Package: $zip"
    return $zip
}

Build-Frontend
if (-not $SkipTests) { Test-Solution }
Publish-Api
Write-MigrationScript
$package = New-Package

if ($Destination) {
    Write-Step "Copying to $Destination"
    Copy-Item $package -Destination $Destination -Force
    Write-Done 'Copied'
}

Write-Host "`nNext: follow docs\DEPLOY.md, 'Deploying a new version'." -ForegroundColor Yellow
