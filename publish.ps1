# Publish AI Browser - Self-Contained Deployment
# This script creates a self-contained executable with all dependencies bundled

param(
    [string]$Configuration = "Release",
    [string]$OutputDir = ".\publish"
)

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "AI Chat Browser - Self-Contained Build" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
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

# Clean previous builds
Write-Host "Cleaning previous builds..." -ForegroundColor Cyan
if (Test-Path $OutputDir) {
    Remove-Item -Path $OutputDir -Recurse -Force
}
dotnet clean -c $Configuration --nologo

Write-Host ""

# Restore NuGet packages
Write-Host "Restoring NuGet packages..." -ForegroundColor Cyan
dotnet restore --nologo
if ($LASTEXITCODE -ne 0) {
    Write-Host "ERROR: Failed to restore packages!" -ForegroundColor Red
    exit 1
}

Write-Host ""

# Publish as self-contained single-file executable
Write-Host "Publishing self-contained application..." -ForegroundColor Cyan
Write-Host "Configuration: $Configuration" -ForegroundColor Yellow
Write-Host "Runtime: win-x64" -ForegroundColor Yellow
Write-Host "Output: $OutputDir" -ForegroundColor Yellow
Write-Host ""

dotnet publish `
    -c $Configuration `
    -r win-x64 `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true `
    -p:DebugType=None `
    -p:DebugSymbols=false `
    -o $OutputDir `
    --nologo

if ($LASTEXITCODE -ne 0) {
    Write-Host ""
    Write-Host "ERROR: Publish failed!" -ForegroundColor Red
    exit 1
}

Write-Host ""
Write-Host "========================================" -ForegroundColor Green
Write-Host "Build completed successfully!" -ForegroundColor Green
Write-Host "========================================" -ForegroundColor Green
Write-Host ""

# Get the executable path
$exePath = Join-Path $OutputDir "AIBrowser.exe"
$exeSize = (Get-Item $exePath).Length / 1MB

Write-Host "Executable Information:" -ForegroundColor Cyan
Write-Host "  Location: $exePath" -ForegroundColor Yellow
Write-Host "  Size: $([math]::Round($exeSize, 2)) MB" -ForegroundColor Yellow
Write-Host ""

Write-Host "Deployment Notes:" -ForegroundColor Cyan
Write-Host "  ✓ Self-contained (includes .NET runtime)" -ForegroundColor Green
Write-Host "  ✓ Single executable file" -ForegroundColor Green
Write-Host "  ✓ No installation required" -ForegroundColor Green
Write-Host "  ✓ WebView2 runtime will auto-install on first run" -ForegroundColor Green
Write-Host ""

Write-Host "Distribution:" -ForegroundColor Cyan
Write-Host "  1. Copy AIBrowser.exe to any Windows 10/11 system" -ForegroundColor White
Write-Host "  2. Run AIBrowser.exe (no admin rights needed)" -ForegroundColor White
Write-Host "  3. If WebView2 is missing, it will prompt to install" -ForegroundColor White
Write-Host "  4. Select your network adapter (USB dongle if available)" -ForegroundColor White
Write-Host ""

Write-Host "To run now:" -ForegroundColor Cyan
Write-Host "  .$OutputDir\AIBrowser.exe" -ForegroundColor Yellow
Write-Host ""

# Create a README for distribution
$readmePath = Join-Path $OutputDir "README.txt"
$readmeContent = @"
AI Chat Browser - Self-Contained Edition
=========================================

SYSTEM REQUIREMENTS:
- Windows 10 (version 1809 or later) or Windows 11
- 64-bit (x64) processor
- Internet connection for WebView2 installation (first run only)

INSTALLATION:
1. No installation required! Just copy AIBrowser.exe to any location
2. Double-click AIBrowser.exe to run

FIRST RUN:
- If Microsoft Edge WebView2 Runtime is not installed, the app will offer to install it
- This is a one-time installation (free, ~130MB download)
- The installation requires administrator privileges

NETWORK ADAPTER SELECTION:
- On first run, you'll be prompted to select a network adapter
- If you have a USB Wi-Fi dongle, it will be highlighted
- All browser traffic will route through the selected adapter
- You can change the adapter anytime via the Settings button

FEATURES:
- Secure browsing limited to AI chat platforms
- Network traffic routing through selected adapter
- Clean, modern interface
- No data collection or tracking

ALLOWED WEBSITES:
- ChatGPT (chatgpt.com, chat.openai.com)
- Google Gemini (gemini.google.com)
- Claude AI (claude.ai)
- Sonnet AI (sonnet.ai)

TROUBLESHOOTING:
- If the app doesn't start, ensure WebView2 is installed
- Download WebView2 manually from: https://developer.microsoft.com/microsoft-edge/webview2/
- For network issues, try selecting a different adapter in Settings

VERSION: 1.0.0
"@

Set-Content -Path $readmePath -Value $readmeContent -Encoding UTF8
Write-Host "Created: $readmePath" -ForegroundColor Green
Write-Host ""

Write-Host "Ready for distribution! 🚀" -ForegroundColor Green
