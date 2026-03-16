param(
    [string]$Version = (Get-Date -Format "yyyy.MM.dd"),
    [string]$DownloadUrl = "",
    [switch]$SkipBuild
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$distDir = Join-Path $root "dist"
$exePath = Join-Path $distDir "AttentionerLock.exe"
$releaseDir = Join-Path $root "release"
$packageName = "AttentionerLock-$Version-win-portable"
$stageDir = Join-Path $releaseDir ($packageName + "_stage_" + (Get-Date -Format "yyyyMMddHHmmss"))
$zipPath = Join-Path $releaseDir ($packageName + ".zip")
$shaPath = $zipPath + ".sha256.txt"
$manifestPath = Join-Path $releaseDir "latest.json"

if (-not $SkipBuild) {
    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root "build-win.ps1")
    if ($LASTEXITCODE -ne 0) {
        throw "Build failed with exit code $LASTEXITCODE"
    }
}

if (-not (Test-Path $exePath)) {
    throw "Build output not found: $exePath"
}

if (-not (Test-Path $releaseDir)) {
    New-Item -ItemType Directory -Path $releaseDir | Out-Null
}

New-Item -ItemType Directory -Path $stageDir | Out-Null

Copy-Item -Path $exePath -Destination (Join-Path $stageDir "AttentionerLock.exe") -Force

$readmePath = Join-Path $root "README.md"
if (Test-Path $readmePath) {
    Copy-Item -Path $readmePath -Destination (Join-Path $stageDir "README.md") -Force
}

$runBat = Join-Path $root "Run-AttentionerLock.bat"
if (Test-Path $runBat) {
    Copy-Item -Path $runBat -Destination (Join-Path $stageDir "Run-AttentionerLock.bat") -Force
}

$releaseNotePath = Join-Path $stageDir "RELEASE-NOTES.txt"
@(
    "AttentionerLock Windows Portable Package"
    "Version: $Version"
    "Build Time: $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')"
    ""
    "Run:"
    "  - Double click AttentionerLock.exe"
    "  - or run Run-AttentionerLock.bat"
    ""
    "Data storage:"
    "  - Config: %APPDATA%\\AttentionerLock\\config.ini"
    "  - History: %APPDATA%\\AttentionerLock\\focus-history.csv"
    ""
    "Known limitations:"
    "  - Ctrl+Alt+Del cannot be blocked by normal user-mode applications."
) | Set-Content -Path $releaseNotePath -Encoding UTF8

if (Test-Path $zipPath) {
    try {
        Remove-Item -Path $zipPath -Force -ErrorAction Stop
    }
    catch {
        $zipPath = Join-Path $releaseDir ($packageName + "-" + (Get-Date -Format "yyyyMMddHHmmss") + ".zip")
        $shaPath = $zipPath + ".sha256.txt"
    }
}

Compress-Archive -Path $stageDir -DestinationPath $zipPath -CompressionLevel Optimal

$hash = Get-FileHash -Path $zipPath -Algorithm SHA256
@(
    "File: $($hash.Path)"
    "SHA256: $($hash.Hash)"
) | Set-Content -Path $shaPath -Encoding ASCII

$manifest = [ordered]@{
    latestVersion = $Version
    downloadUrl = $DownloadUrl
    packageFile = [System.IO.Path]::GetFileName($zipPath)
    sha256 = $hash.Hash
    publishedAt = (Get-Date -Format "yyyy-MM-ddTHH:mm:ssK")
}
$manifest | ConvertTo-Json -Depth 3 | Set-Content -Path $manifestPath -Encoding UTF8

try {
    Remove-Item -Path $stageDir -Recurse -Force -ErrorAction Stop
}
catch {
    # Keep stage folder if locked by external process.
}

Write-Host "Publish package created:"
Write-Host "  ZIP: $zipPath"
Write-Host "  SHA: $shaPath"
Write-Host "  Manifest: $manifestPath"
