Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$srcDir = Join-Path $root "src\\AttentionerLock"
$outDir = Join-Path $root "dist"
$exePath = Join-Path $outDir "AttentionerLock.exe"
$buildTempDir = Join-Path $env:TEMP "AttentionerLock-build"
$stagedExePath = Join-Path $buildTempDir "AttentionerLock.exe"
$iconPath = Join-Path $root "assets\\app.ico"
$legacyNewExePath = Join-Path $outDir "AttentionerLock.new.exe"
$legacyPreviewExePath = Join-Path $outDir "AttentionerLock.preview.exe"

if (!(Test-Path $outDir)) {
    New-Item -ItemType Directory -Path $outDir | Out-Null
}

if (!(Test-Path $buildTempDir)) {
    New-Item -ItemType Directory -Path $buildTempDir -Force | Out-Null
}

function Remove-StaleCscTmpFiles {
    param([Parameter(Mandatory = $true)][string]$TargetDir)

    $tmpFiles = Get-ChildItem -Path $TargetDir -Filter "CSC*.TMP" -File -ErrorAction SilentlyContinue
    foreach ($tmp in $tmpFiles) {
        try {
            Remove-Item -Path $tmp.FullName -Force -ErrorAction Stop
        }
        catch {
            # Fallback to cmd delete; some temp files are denied by PowerShell API.
            & cmd.exe /c "del /f /q `"$($tmp.FullName)`" >nul 2>nul" | Out-Null
        }
    }
}

# Clean stale csc temp files from previous builds.
Remove-StaleCscTmpFiles -TargetDir $outDir
Remove-StaleCscTmpFiles -TargetDir $buildTempDir

# Clean legacy fallback build outputs; keep only the main exe.
foreach ($legacyExe in @($legacyNewExePath, $legacyPreviewExePath)) {
    if (Test-Path $legacyExe) {
        try {
            Remove-Item -Path $legacyExe -Force -ErrorAction Stop
        }
        catch {
            # Ignore permission-denied legacy files from older builds.
        }
    }
}

$compiler = "C:\\Windows\\Microsoft.NET\\Framework64\\v4.0.30319\\csc.exe"
if (!(Test-Path $compiler)) {
    $compiler = "C:\\Windows\\Microsoft.NET\\Framework\\v4.0.30319\\csc.exe"
}

if (!(Test-Path $compiler)) {
    throw "csc.exe not found. .NET Framework compiler is required."
}

$sources = Get-ChildItem -Path $srcDir -Filter *.cs | ForEach-Object { $_.FullName }
if ($sources.Count -eq 0) {
    throw "No C# source files found under $srcDir"
}

$args = @(
    "/nologo"
    "/target:winexe"
    "/platform:anycpu"
    "/optimize+"
    "/out:$stagedExePath"
    "/r:System.dll"
    "/r:System.Core.dll"
    "/r:System.Drawing.dll"
    "/r:System.Windows.Forms.dll"
)
if (Test-Path $iconPath) {
    $args += "/win32icon:$iconPath"
}
$args += $sources

& $compiler $args
if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed with exit code $LASTEXITCODE"
}

# Copy build artifact to dist. If the target exe is in use, fail explicitly.
try {
    Copy-Item -Path $stagedExePath -Destination $exePath -Force -ErrorAction Stop
}
catch [System.IO.IOException] {
    throw "Target file is in use: $exePath. Please close the running app and build again."
}

# Best-effort post-cleanup for temporary compiler files.
Remove-StaleCscTmpFiles -TargetDir $buildTempDir
Remove-StaleCscTmpFiles -TargetDir $outDir

Write-Host "Build success: $exePath"
