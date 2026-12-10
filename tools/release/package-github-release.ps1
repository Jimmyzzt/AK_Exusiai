param(
    [Parameter(Mandatory)]
    [ValidatePattern('^v[0-9][A-Za-z0-9.-]*$')]
    [string]$Tag,

    [switch]$UploadDraft,

    [ValidatePattern('^[0-9a-f]{40}$')]
    [string]$TargetCommit
)

$ErrorActionPreference = 'Stop'
if ($UploadDraft -and -not $TargetCommit) {
    throw 'Specify the full Git commit SHA used to build both packages.'
}

$root = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$output = Join-Path $root "dist/github/$Tag"
$files = 'AK_Exusiai.dll', 'AK_Exusiai.pck', 'AK_Exusiai.json'
$packages = foreach ($branch in 'public', 'public-beta') {
    $folder = if ($branch -eq 'public') { 'public' } else { 'public-beta-0.114.0' }
    $source = Join-Path $root "dist/workshop/$folder"
    $inputs = foreach ($file in $files) {
        $item = Get-Item -LiteralPath (Join-Path $source $file)
        if ($item.PSIsContainer -or $item.Length -eq 0) {
            throw "Invalid release file: $item"
        }
        $item.FullName
    }

    $manifest = Get-Content -LiteralPath (Join-Path $source 'AK_Exusiai.json') -Raw | ConvertFrom-Json
    if ($manifest.id -ne 'AK_Exusiai' -or -not $manifest.min_game_version) {
        throw "Invalid mod manifest for $branch."
    }

    [pscustomobject]@{
        Name = "AK_Exusiai-$Tag-$branch-sts2-$($manifest.min_game_version).zip"
        Inputs = $inputs
    }
}

New-Item -ItemType Directory -Path $output -Force | Out-Null
$archives = foreach ($package in $packages) {
    $archive = Join-Path $output $package.Name
    Compress-Archive -LiteralPath $package.Inputs -DestinationPath $archive -Force
    $archive
}
Get-FileHash -LiteralPath $archives -Algorithm SHA256

if ($UploadDraft) {
    & gh release create $Tag @archives --repo Jimmyzzt/AK_Exusiai --target $TargetCommit --title "AK Exusiai $Tag" --draft
    if ($LASTEXITCODE -ne 0) { throw 'GitHub draft creation failed. The ZIP files are available for manual upload.' }
}
