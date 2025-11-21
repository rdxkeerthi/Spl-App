# Build AI Browser - C# WPF Edition
# This script builds the application in Release configuration

Write-Host "Building AI Chat Browser (C# WPF)..." -ForegroundColor Cyan
Write-Host ""

# Check if .NET 8 SDK is installed
$dotnetVersion = dotnet --version 2>$null
if ($LASTEXITCODE -ne 0) {
    Write-Host "ERROR: .NET SDK not found!" -ForegroundColor Red
    Write-Host "Please install .NET 8.0 SDK from: https://dotnet.microsoft.com/download/dotnet/8.0" -ForegroundColor Yellow
    exit 1
}

Write-Host "Found .NET SDK version: $dotnetVersion" -ForegroundColor Green
Write-Host ""

# Restore NuGet packages
Write-Host "Restoring NuGet packages..." -ForegroundColor Cyan
dotnet restore
if ($LASTEXITCODE -ne 0) {
    Write-Host "ERROR: Failed to restore packages!" -ForegroundColor Red
    exit 1
}

Write-Host ""

# Build in Release configuration
Write-Host "Building in Release configuration..." -ForegroundColor Cyan
dotnet build -c Release --no-restore
if ($LASTEXITCODE -ne 0) {
    Write-Host "ERROR: Build failed!" -ForegroundColor Red
    exit 1
}

Write-Host ""
Write-Host "Build completed successfully!" -ForegroundColor Green
Write-Host ""
Write-Host "Executable location:" -ForegroundColor Cyan
Write-Host "  bin\Release\net8.0-windows\AIBrowser.exe" -ForegroundColor Yellow
Write-Host ""
Write-Host "To run the application:" -ForegroundColor Cyan
Write-Host "  dotnet run" -ForegroundColor Yellow
Write-Host "  or" -ForegroundColor Yellow
Write-Host "  .\bin\Release\net8.0-windows\AIBrowser.exe" -ForegroundColor Yellow
Write-Host ""
