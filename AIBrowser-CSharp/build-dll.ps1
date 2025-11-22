# Build AIBrowser as DLL for SEB Integration
# This script builds the AIBrowser project as a .NET Framework 4.8 DLL

param(
    [string]$Configuration = "Release",
    [string]$OutputDir = "FinalBuild"
)

Write-Host "=====================================" -ForegroundColor Cyan
Write-Host "  AIBrowser DLL Build Script" -ForegroundColor Cyan
Write-Host "=====================================" -ForegroundColor Cyan
Write-Host ""

# Check if dotnet is available
if (!(Get-Command dotnet -ErrorAction SilentlyContinue)) {
    Write-Host "ERROR: dotnet CLI not found. Please install .NET SDK." -ForegroundColor Red
    exit 1
}

# Clean previous build
Write-Host "[1/5] Cleaning previous build..." -ForegroundColor Yellow
if (Test-Path "bin") {
    Remove-Item -Path "bin" -Recurse -Force
}
if (Test-Path "obj") {
    Remove-Item -Path "obj" -Recurse -Force
}
if (Test-Path $OutputDir) {
    Remove-Item -Path $OutputDir -Recurse -Force
}

# Restore NuGet packages
Write-Host "[2/5] Restoring NuGet packages..." -ForegroundColor Yellow
dotnet restore
if ($LASTEXITCODE -ne 0) {
    Write-Host "ERROR: NuGet restore failed" -ForegroundColor Red
    exit 1
}

# Build the project
Write-Host "[3/5] Building AIBrowser.dll ($Configuration)..." -ForegroundColor Yellow
dotnet build AIBrowser.csproj -c $Configuration -f net48 --no-restore
if ($LASTEXITCODE -ne 0) {
    Write-Host "ERROR: Build failed" -ForegroundColor Red
    exit 1
}

# Create output directory
Write-Host "[4/5] Creating output directory..." -ForegroundColor Yellow
New-Item -ItemType Directory -Force -Path $OutputDir | Out-Null

# Copy DLL and dependencies
Write-Host "[5/5] Copying DLL and dependencies to $OutputDir..." -ForegroundColor Yellow

$SourceDir = "bin\$Configuration\net48"

# Copy main DLL
Copy-Item "$SourceDir\AIBrowser.dll" -Destination $OutputDir -Force
Write-Host "  ✓ AIBrowser.dll" -ForegroundColor Green

# Copy dependencies
$dependencies = @(
    "Microsoft.Web.WebView2.Core.dll",
    "Microsoft.Web.WebView2.Wpf.dll",
    "Newtonsoft.Json.dll"
)

foreach ($dep in $dependencies) {
    if (Test-Path "$SourceDir\$dep") {
        Copy-Item "$SourceDir\$dep" -Destination $OutputDir -Force
        Write-Host "  ✓ $dep" -ForegroundColor Green
    }
    else {
        Write-Host "  ⚠ $dep not found" -ForegroundColor Yellow
    }
}

# Copy runtimes folder (WebView2 native loader)
if (Test-Path "$SourceDir\runtimes") {
    Copy-Item "$SourceDir\runtimes" -Destination $OutputDir -Recurse -Force
    Write-Host "  ✓ runtimes\ folder" -ForegroundColor Green
}

Write-Host ""
Write-Host "=====================================" -ForegroundColor Cyan
Write-Host "  Build Complete!" -ForegroundColor Green
Write-Host "=====================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Output location: $OutputDir" -ForegroundColor Cyan
Write-Host ""
Write-Host "Files ready for SEB integration:" -ForegroundColor White
Get-ChildItem $OutputDir -Recurse -File | ForEach-Object {
    Write-Host "  - $($_.FullName.Replace((Get-Location).Path + '\', ''))" -ForegroundColor Gray
}
Write-Host ""
Write-Host "Next steps:" -ForegroundColor Yellow
Write-Host "  1. Copy files from $OutputDir to SEB installation folder" -ForegroundColor White
Write-Host "  2. Modify SEB source code to integrate AIBrowser.dll" -ForegroundColor White
Write-Host "  3. Rebuild SEB with the integration" -ForegroundColor White
Write-Host ""
