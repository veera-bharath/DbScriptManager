#Requires -Version 5.1
<#
.SYNOPSIS
    Installs a package made by publish.ps1 into the IIS site folder on the test server.

.DESCRIPTION
    1. Unpacks the zip next to it.
    2. Takes the site offline (app_offline.htm: IIS stops the app and shows a maintenance page).
    3. Applies migrate.sql with the deploy login (idempotent: only missing migrations run).
    4. Mirrors the new files into the site folder (keeps .\logs).
    5. Brings the site back online and checks /health.
    If the migration fails, the old files stay in place and the site stays offline, so nothing runs against a
    half-migrated database. Fix the cause and run the script again.

.PARAMETER Package
    The DbScriptManager-<timestamp>.zip from publish.ps1.

.PARAMETER SitePath
    The IIS site's physical folder, e.g. D:\Sites\DbScriptManager.

.PARAMETER SqlServer
    SQL Server instance (e.g. <server>\<instance>). Default localhost.

.PARAMETER Database
    Default DbScriptManager.

.PARAMETER DeployLogin
    SQL login with db_owner (from create-database-and-logins.sql). Its password is asked for.
    Omit to use Windows authentication for the migration.

.PARAMETER HealthUrl
    e.g. https://dbscripts.example.local/health. Skipped when omitted.

.EXAMPLE
    .\install.ps1 -Package .\DbScriptManager-20261127-1515.zip -SitePath D:\Sites\DbScriptManager `
        -SqlServer "<server>\<instance>" -DeployLogin dsm_deploy -HealthUrl https://<server>/health
#>
param(
    [Parameter(Mandatory)] [string]$Package,
    [Parameter(Mandatory)] [string]$SitePath,
    [string]$SqlServer = 'localhost',
    [string]$Database = 'DbScriptManager',
    [string]$DeployLogin,
    [string]$HealthUrl
)

$ErrorActionPreference = 'Stop'
$OfflineFile = 'app_offline.htm'

function Write-Step([string]$Message) { Write-Host "`n>> $Message" -ForegroundColor Cyan }
function Write-Done([string]$Message) { Write-Host "   [OK] $Message" -ForegroundColor Green }

function Expand-Package {
    Write-Step "Unpacking $Package"
    $target = Join-Path ([IO.Path]::GetTempPath()) ("dsm-install-" + [Guid]::NewGuid().ToString('N'))
    Expand-Archive -Path $Package -DestinationPath $target
    foreach ($required in 'migrate.sql', 'DbScriptManager\DbScriptManager.Api.dll') {
        if (-not (Test-Path (Join-Path $target $required))) { throw "The package has no $required; is it from publish.ps1?" }
    }
    Write-Done "Unpacked to $target"
    return $target
}

function Set-Offline {
    New-Item -ItemType Directory -Force -Path $SitePath | Out-Null
    $page = '<!doctype html><html><head><meta charset="utf-8"><title>Updating</title></head>' +
        '<body style="font-family:Segoe UI,sans-serif;text-align:center;padding:64px">' +
        '<h1>DB Script Manager is being updated</h1><p>Try again in a minute.</p></body></html>'
    Set-Content -Path (Join-Path $SitePath $OfflineFile) -Value $page -Encoding utf8
    # Give IIS a moment to shut the app down and release its files.
    Start-Sleep -Seconds 3
    Write-Done 'Site is offline'
}

function Invoke-Migration([string]$ScriptPath) {
    Write-Step "Applying migrations to $SqlServer / $Database"
    # -I: QUOTED_IDENTIFIER ON, required for the filtered unique indexes. -b: stop on the first error.
    $arguments = @('-S', $SqlServer, '-d', $Database, '-I', '-b', '-i', $ScriptPath)
    if ($DeployLogin) {
        $credential = Get-Credential -UserName $DeployLogin -Message "Password for SQL login $DeployLogin"
        $env:SQLCMDPASSWORD = $credential.GetNetworkCredential().Password
        $arguments += @('-U', $DeployLogin)
    }
    else {
        $arguments += '-E'
    }

    try {
        & sqlcmd @arguments
        if ($LASTEXITCODE -ne 0) { throw "Migration failed (sqlcmd exit code $LASTEXITCODE). The site stays offline." }
    }
    finally {
        Remove-Item Env:\SQLCMDPASSWORD -ErrorAction SilentlyContinue
    }
    Write-Done 'Database is up to date'
}

function Copy-Site([string]$Source) {
    Write-Step "Copying files to $SitePath"
    # /MIR removes files that are no longer part of the app; logs and the offline page are kept.
    & robocopy $Source $SitePath /MIR /XD logs /XF $OfflineFile /NFL /NDL /NJH /NP /R:3 /W:2
    if ($LASTEXITCODE -ge 8) { throw "Copying failed (robocopy exit code $LASTEXITCODE). The site stays offline." }
    $global:LASTEXITCODE = 0
    Write-Done 'Files copied'
}

function Set-Online {
    Remove-Item (Join-Path $SitePath $OfflineFile) -Force
    Write-Done 'Site is online'
}

function Test-Health {
    if (-not $HealthUrl) { return }
    Write-Step "Checking $HealthUrl"
    for ($attempt = 1; $attempt -le 10; $attempt++) {
        try {
            $response = Invoke-WebRequest -Uri $HealthUrl -UseBasicParsing -TimeoutSec 15
            if ($response.StatusCode -eq 200) { Write-Done "Healthy: $($response.Content)"; return }
        }
        catch { Start-Sleep -Seconds 3 }
    }
    throw "The site did not report healthy. See docs\DEPLOY.md, 'Troubleshooting'."
}

$unpacked = Expand-Package
try {
    Set-Offline
    Invoke-Migration (Join-Path $unpacked 'migrate.sql')
    Copy-Site (Join-Path $unpacked 'DbScriptManager')
    Set-Online
    Test-Health
}
finally {
    Remove-Item $unpacked -Recurse -Force -ErrorAction SilentlyContinue
}
