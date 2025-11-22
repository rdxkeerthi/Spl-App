# SEB Integration Guide: AI Browser with USB Dongle Network Isolation

## Overview

This guide explains how to integrate the AIBrowser.dll into Safe Exam Browser (SEB) 3.9, enabling students to access AI chat platforms through a USB Wi-Fi dongle while SEB continues using the system's internal Wi-Fi adapter.

## Architecture

```
┌─────────────────────────────────────────────────────────────┐
│ Safe Exam Browser (SEB) Process                            │
│                                                             │
│  ┌──────────────┐         ┌──────────────────────┐        │
│  │ SEB Main     │  Ctrl+P │ AIBrowser.dll        │        │
│  │ Window       │────────▶│ PublicEntry.         │        │
│  │ (Kiosk Mode) │         │ OpenFloatingBrowser()│        │
│  └──────────────┘         └──────────────────────┘        │
│         │                           │                      │
│         │ System WiFi               │ USB Dongle           │
│         ▼                           ▼                      │
│  ┌──────────────┐         ┌──────────────────────┐        │
│  │ Internal     │         │ External USB         │        │
│  │ WiFi Adapter │         │ WiFi Adapter         │        │
│  └──────────────┘         └──────────────────────┘        │
└─────────────────────────────────────────────────────────────┘
```

## Step 1: Build AIBrowser.dll

### Prerequisites

- Visual Studio 2022 or .NET SDK 8.0+
- .NET Framework 4.8 SDK
- PowerShell 5.1+

### Build Instructions

```powershell
cd C:\Users\admin\Downloads\Spl-app\AIBrowser-CSharp
.\build-dll.ps1
```

This will create the `FinalBuild` folder with:
- `AIBrowser.dll` (main library)
- `Microsoft.Web.WebView2.Core.dll`
- `Microsoft.Web.WebView2.Wpf.dll`
- `Newtonsoft.Json.dll`
- `runtimes\` folder (WebView2 native loader)

## Step 2: Locate SEB Installation

Default SEB installation paths:
- **Installed Version**: `C:\Program Files\SafeExamBrowser\Application\`
- **Portable Version**: `<SEB_FOLDER>\Application\`

For development, you'll need the **SEB source code**:

```powershell
git clone https://github.com/SafeExamBrowser/seb-win-refactoring.git
cd seb-win-refactoring
git checkout 3.9.0
```

## Step 3: Copy AIBrowser.dll to SEB

### Option A: Quick Test (Copy to Installed SEB)

```powershell
# Copy all files from FinalBuild to SEB installation
Copy-Item "FinalBuild\*" -Destination "C:\Program Files\SafeExamBrowser\Application\" -Recurse -Force
```

### Option B: Development Integration

Copy to SEB source code output directory:

```powershell
$SEBOutputDir = "C:\Users\admin\Downloads\Spl-app\seb-win-refactoring-3.9.0\seb-win-refactoring-3.9.0\SafeExamBrowser.Client\bin\x64\Release\net48"

Copy-Item "FinalBuild\*" -Destination $SEBOutputDir -Recurse -Force
```

## Step 4: Modify SEB Source Code

### 4.1 Add Reference to AIBrowser.dll

Open `SafeExamBrowser.Client.csproj` and add:

```xml
<ItemGroup>
  <Reference Include="AIBrowser">
    <HintPath>$(OutputPath)\AIBrowser.dll</HintPath>
    <Private>True</Private>
  </Reference>
</ItemGroup>
```

### 4.2 Add Ctrl+P Keybinding Handler

Open `SafeExamBrowser.Client\UI\MainWindow.xaml.cs` (or the main window class).

Add this method:

```csharp
protected override void OnPreviewKeyDown(KeyEventArgs e)
{
    base.OnPreviewKeyDown(e);
    
    // Ctrl+P to toggle AI Browser
    if (e.Key == Key.P && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
    {
        try
        {
            // Check if USB dongle is available
            if (!AIBrowser.PublicEntry.IsUSBDongleAvailable())
            {
                MessageBox.Show(
                    "USB Wi-Fi dongle not detected.\n\n" +
                    "Please ensure:\n" +
                    "1. Dongle is plugged into USB port\n" +
                    "2. Dongle has obtained an IP address\n" +
                    "3. Dongle is enabled in Network Connections\n\n" +
                    "Then try again.",
                    "AI Browser - Dongle Not Found",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning
                );
                e.Handled = true;
                return;
            }

            // Toggle AI Browser
            AIBrowser.PublicEntry.ToggleBrowser();
            e.Handled = true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Failed to open AI Browser:\n{ex.Message}",
                "AI Browser Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error
            );
        }
    }
}
```

Add required using statements at the top:

```csharp
using System.Windows.Input;
using System.Windows;
```

### 4.3 Enable Copy-Paste in AI Browser Only

SEB typically blocks clipboard operations. To enable clipboard only in AI Browser:

**Option 1: Conditional Clipboard Blocking**

Find the clipboard blocking code in SEB (usually in a clipboard monitor service). Modify it to check if AI Browser is open:

```csharp
private bool ShouldBlockClipboard()
{
    // Allow clipboard if AI Browser is open
    if (AIBrowser.PublicEntry.IsBrowserOpen())
    {
        return false;
    }
    
    // Block clipboard in SEB
    return true;
}
```

**Option 2: Use AIBrowser's Clipboard Control**

In SEB's clipboard monitor, add:

```csharp
// When AI Browser opens
AIBrowser.PublicEntry.SetClipboardEnabled(true);

// When AI Browser closes
AIBrowser.PublicEntry.SetClipboardEnabled(false);
```

The AIBrowser.dll will automatically clear the clipboard when it closes.

## Step 5: Configure SEB Settings

### Allow Background Processes

If SEB blocks background processes, you need to whitelist the local proxy server that AIBrowser uses.

In SEB configuration (`.seb` file or admin settings):

```json
{
  "allowedProcesses": [
    {
      "executable": "SafeExamBrowser.exe",
      "allowedSubprocesses": true
    }
  ]
}
```

This allows AIBrowser's proxy server to run as a subprocess.

## Step 6: Build Modified SEB

```powershell
cd C:\Users\admin\Downloads\Spl-app\seb-win-refactoring-3.9.0\seb-win-refactoring-3.9.0

# Restore NuGet packages
dotnet restore

# Build in Release mode for x64
dotnet build -c Release -p:Platform=x64

# Output will be in:
# SafeExamBrowser.Client\bin\x64\Release\net48\SafeExamBrowser.exe
```

## Step 7: Deploy Modified SEB

### For Testing

Run directly from build output:

```powershell
cd SafeExamBrowser.Client\bin\x64\Release\net48
.\SafeExamBrowser.exe
```

### For Production

Copy the entire output folder to a deployment location:

```powershell
$DeployPath = "C:\Program Files\SafeExamBrowser-AIBrowser"

Copy-Item "SafeExamBrowser.Client\bin\x64\Release\net48\*" -Destination $DeployPath -Recurse -Force
```

## Step 8: Test the Integration

### Test Checklist

1. **Launch SEB**
   ```powershell
   .\SafeExamBrowser.exe
   ```

2. **Connect USB Wi-Fi Dongle**
   - Plug in USB dongle
   - Wait for Windows to assign IP address
   - Verify in Network Connections that dongle is active

3. **Open AI Browser**
   - Press `Ctrl+P` in SEB
   - Floating window should appear in bottom-right corner
   - Status banner should show "USB Dongle: Connected"

4. **Test Network Isolation**
   - In SEB main window, visit https://ipify.org → should show system WiFi IP
   - In AI Browser, visit https://ipify.org → should show USB dongle IP
   - IPs should be different, confirming isolation

5. **Test URL Filtering**
   - In AI Browser, try to visit https://google.com → should be blocked
   - Try to visit https://chat.openai.com → should work
   - Try to visit https://gemini.google.com → should work

6. **Test Clipboard**
   - In SEB main window, try to copy text → should be blocked/cleared
   - In AI Browser, copy text from ChatGPT → should work
   - Paste into ChatGPT input → should work
   - Close AI Browser → clipboard should be cleared

7. **Test Dongle Disconnection**
   - With AI Browser open, unplug USB dongle
   - Status banner should turn red: "USB Dongle: Disconnected"
   - After 5 seconds, AI Browser should auto-close
   - Error message should appear

## Troubleshooting

### "AIBrowser.dll not found"

**Cause**: DLL not in SEB output directory

**Solution**:
```powershell
Copy-Item "FinalBuild\AIBrowser.dll" -Destination "<SEB_OUTPUT_DIR>" -Force
```

### "WebView2 Runtime not found"

**Cause**: Microsoft Edge WebView2 Runtime not installed

**Solution**:
Download and install from: https://developer.microsoft.com/microsoft-edge/webview2/

### "USB dongle not detected"

**Cause**: Dongle not connected or no IP assigned

**Solution**:
1. Check dongle is plugged in
2. Open Network Connections (ncpa.cpl)
3. Verify dongle adapter shows "Connected" with IP address
4. Try disabling/enabling the adapter

### "Network isolation not working"

**Cause**: Proxy not binding to USB adapter

**Solution**:
1. Check that USB adapter has valid IPv4 address
2. Verify no firewall is blocking localhost proxy (port 127.0.0.1:random)
3. Check Windows Event Viewer for errors

### "Clipboard still blocked in AI Browser"

**Cause**: SEB's clipboard monitor is too aggressive

**Solution**:
Modify SEB's clipboard blocking code to check `AIBrowser.PublicEntry.IsBrowserOpen()` before blocking.

## File Deployment Structure

After integration, SEB folder should contain:

```
C:\Program Files\SafeExamBrowser\Application\
├── SafeExamBrowser.exe (modified)
├── SafeExamBrowser.Client.dll (modified)
├── AIBrowser.dll ← NEW
├── Microsoft.Web.WebView2.Core.dll ← NEW
├── Microsoft.Web.WebView2.Wpf.dll ← NEW
├── Newtonsoft.Json.dll ← NEW
├── runtimes\ ← NEW
│   └── win-x64\
│       └── native\
│           └── WebView2Loader.dll
└── (other SEB files...)
```

## Security Considerations

### Network Isolation

- **SEB traffic**: Uses system's default network adapter (internal WiFi)
- **AI Browser traffic**: Forced through USB dongle via local proxy
- **Isolation method**: Socket-level binding (no admin required)
- **Limitation**: Some system DNS queries may still use default adapter

### Clipboard Security

- **SEB**: Clipboard blocked (existing SEB behavior)
- **AI Browser**: Clipboard enabled only when window has focus
- **Auto-clear**: Clipboard cleared when AI Browser closes
- **Risk**: User could copy exam content to AI Browser (monitor clipboard logs)

### Process Isolation

- **Same process**: AI Browser runs in SEB process
- **Separate window**: Floating window, not embedded
- **No DOM access**: AI Browser cannot access SEB's web content
- **Sandboxed**: WebView2 runs in separate process

## Advanced Configuration

### Custom Keybinding

To change from Ctrl+P to another key, modify the keybinding handler:

```csharp
// Change to Ctrl+Shift+A
if (e.Key == Key.A && 
    (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control &&
    (Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift)
{
    AIBrowser.PublicEntry.ToggleBrowser();
    e.Handled = true;
}
```

### Custom Window Position

To open AI Browser in a specific position:

```csharp
var bounds = new System.Drawing.Rectangle(
    x: 100,      // Left
    y: 100,      // Top
    width: 500,  // Width
    height: 700  // Height
);

var sebHandle = new System.Windows.Interop.WindowInteropHelper(this).Handle;
AIBrowser.PublicEntry.OpenFloatingBrowser(sebHandle, bounds);
```

### Add More Allowed Sites

Edit `FloatingBrowserWindow.xaml.cs`, method `IsUrlAllowed()`:

```csharp
string[] allowedDomains = new[]
{
    "chat.openai.com",
    "chatgpt.com",
    "gemini.google.com",
    "claude.ai",
    "comet.ai",
    "your-custom-llm.com", // Add here
    "api.ipify.org"
};
```

Rebuild AIBrowser.dll and copy to SEB.

## Support

For issues:

1. Check Windows Event Viewer (Application logs)
2. Enable SEB debug logging
3. Check AIBrowser initialization in SEB console output
4. Verify USB dongle has IP address
5. Test AIBrowser.dll standalone (run `AIBrowser.PublicEntry.OpenBrowser()` from test app)

## License & Credits

- **AIBrowser**: Custom integration for SEB
- **Safe Exam Browser**: https://safeexambrowser.org/
- **WebView2**: Microsoft Edge WebView2 Runtime
- **Network Isolation**: Socket-level binding via .NET SocketsHttpHandler

---

**Integration Complete!** 🎉

Press `Ctrl+P` in SEB to open AI Browser.
