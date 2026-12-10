param(
    [Parameter(Mandatory)]
    [ValidateSet('public', 'public-beta')]
    [string]$Branch,

    [switch]$Upload,

    [string]$ChangeNote = ''
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
[xml]$local = Get-Content -LiteralPath (Join-Path $root 'local.props')
$game = [string]$local.Project.PropertyGroup.Sts2Dir
$steamData = Join-Path $game 'data_sts2_windows_x86_64'
$folder = if ($Branch -eq 'public') { 'public' } else { 'public-beta-0.114.0' }
$content = Join-Path $root "dist/workshop/$folder"
$project = Join-Path $PSScriptRoot 'WorkshopUpload/WorkshopUpload.csproj'
$action = if ($Upload) { 'upload' } else { 'check' }

& dotnet build $project "-p:SteamDataDir=$steamData" --nologo
if ($LASTEXITCODE -ne 0) { throw 'Workshop uploader build failed.' }
& dotnet (Join-Path $PSScriptRoot 'WorkshopUpload/bin/Debug/net9.0/WorkshopUpload.dll') $Branch $content $action $ChangeNote
if ($LASTEXITCODE -ne 0) { throw 'Workshop operation did not succeed. See the Steam result above.' }
