param(
    [string]$Version = "1.0.0",
    [switch]$SkipBuild
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$issPath = Join-Path $root "installer\\AttentionerLock.iss"
$releaseDir = Join-Path $root "release"
$buildStamp = Get-Date -Format "yyyyMMddHHmmss"
$tempOutputDir = Join-Path $env:TEMP "AttentionerLock-installer-output"
$setupName = "AttentionerLock-" + $Version + "-setup-" + $buildStamp + ".exe"
$tempSetupPath = Join-Path $tempOutputDir $setupName
$setupPath = Join-Path $releaseDir $setupName

if (!(Test-Path $issPath)) {
    throw "Installer script not found: $issPath"
}

if (-not $SkipBuild) {
    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root "build-win.ps1")
    if ($LASTEXITCODE -ne 0) {
        throw "Build failed with exit code $LASTEXITCODE"
    }
}

$compilerCandidates = @(
    (Join-Path ${env:ProgramFiles(x86)} "Inno Setup 6\\ISCC.exe"),
    (Join-Path $env:ProgramFiles "Inno Setup 6\\ISCC.exe"),
    (Join-Path $env:LOCALAPPDATA "Programs\\Inno Setup 6\\ISCC.exe")
)

$iscc = $null
foreach ($candidate in $compilerCandidates) {
    if ($candidate -and (Test-Path $candidate)) {
        $iscc = $candidate
        break
    }
}

if (-not $iscc) {
    throw "ISCC.exe not found. Please install Inno Setup 6 first."
}

if (!(Test-Path $releaseDir)) {
    New-Item -ItemType Directory -Path $releaseDir | Out-Null
}

if (!(Test-Path $tempOutputDir)) {
    New-Item -ItemType Directory -Path $tempOutputDir | Out-Null
}

Get-ChildItem -Path $releaseDir -File -Filter "RCX*.tmp" -ErrorAction SilentlyContinue | ForEach-Object {
    try { Remove-Item -Path $_.FullName -Force -ErrorAction Stop } catch { }
}
Get-ChildItem -Path $releaseDir -File -Filter "*.e32.tmp" -ErrorAction SilentlyContinue | ForEach-Object {
    try { Remove-Item -Path $_.FullName -Force -ErrorAction Stop } catch { }
}

$args = @(
    "/DMyRootDir=$root"
    "/DMyAppVersion=$Version"
    "/DMyBuildStamp=$buildStamp"
    "/DMyOutputDir=$tempOutputDir"
    $issPath
)

& $iscc $args
if ($LASTEXITCODE -ne 0) {
    throw "Installer build failed with exit code $LASTEXITCODE"
}

if (!(Test-Path $tempSetupPath)) {
    throw "Installer output not found: $tempSetupPath"
}

Copy-Item -Path $tempSetupPath -Destination $setupPath -Force

Write-Host "Installer build success:"
Write-Host "  EXE: $setupPath"
