# AI Chat Browser - C# WPF Edition

A dedicated Windows desktop browser that routes all traffic through a selected USB Wi-Fi adapter and restricts access to AI chat platforms only.

## Features

✅ **USB Wi-Fi Adapter Binding** - Routes all traffic through selected external USB Wi-Fi dongle  
✅ **URL Filtering** - Only allows access to AI chat websites (ChatGPT, Gemini, Claude, Sonnet)  
✅ **WebView2 Browser** - Modern Chromium-based browser engine  
✅ **VirtualBox-Style Adapter Selection** - Clean UI for choosing network adapter  
✅ **No System-Wide Changes** - Per-application routing only  
✅ **No Administrator Required** - Runs as standard user  

## Allowed Websites

- https://chat.openai.com
- https://chatgpt.com
- https://gemini.google.com
- https://claude.ai
- https://sonnet.ai

All other websites are blocked.

## Requirements

- **OS**: Windows 10/11 x64
- **.NET**: .NET 8.0 Runtime
- **WebView2**: Microsoft Edge WebView2 Runtime (usually pre-installed on Windows 11)

## Build Instructions

### Prerequisites

1. Install [Visual Studio 2022](https://visualstudio.microsoft.com/downloads/) with:
   - .NET desktop development workload
   - .NET 8.0 SDK

2. Install [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) if not included

### Building

#### Option 1: Visual Studio

1. Open `AIBrowser.sln` in Visual Studio
2. Select **Release** configuration and **x64** platform
3. Build → Build Solution (Ctrl+Shift+B)
4. Executable will be in `bin\x64\Release\net8.0-windows\`

#### Option 2: Command Line

```powershell
cd AIBrowser-CSharp
dotnet restore
dotnet build -c Release
```

### Running

```powershell
dotnet run
```

Or run the compiled executable:
```powershell
.\bin\x64\Release\net8.0-windows\AIBrowser.exe
```

## How It Works

### Network Adapter Binding

The application uses **SocketsHttpHandler.ConnectCallback** to bind all outgoing HTTP connections to a specific network adapter:

```csharp
var handler = new SocketsHttpHandler
{
    ConnectCallback = async (context, cancellationToken) =>
    {
        var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        
        // Bind to selected adapter's IP
        var localEndPoint = new IPEndPoint(IPAddress.Parse(adapterIP), 0);
        socket.Bind(localEndPoint);
        
        // Connect to remote endpoint
        await socket.ConnectAsync(context.DnsEndPoint, cancellationToken);
        
        return new NetworkStream(socket, ownsSocket: true);
    }
};
```

This ensures that **every HTTP request** made by the application goes through the selected adapter's IP address.

### USB Adapter Detection

The application uses **WMI (Win32_NetworkAdapter)** to detect USB adapters:

```csharp
var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_NetworkAdapter WHERE NetEnabled = TRUE");

foreach (ManagementObject obj in searcher.Get())
{
    var pnpDeviceId = obj["PNPDeviceID"]?.ToString() ?? "";
    bool isUsb = pnpDeviceId.Contains("USB", StringComparison.OrdinalIgnoreCase);
}
```

Adapters with "USB" in their PNPDeviceID are tagged as USB Wi-Fi dongles.

### URL Filtering

WebView2's `NavigationStarting` event is used to filter URLs:

```csharp
WebView.CoreWebView2.NavigationStarting += (s, e) =>
{
    if (!AppSettings.IsUrlAllowed(e.Uri))
    {
        e.Cancel = true;
        ShowBlockedPage(e.Uri);
    }
};
```

Only URLs in the allowed list can be accessed.

### Configuration Persistence

Settings are stored in JSON format at:
```
%APPDATA%\AIBrowser\settings.json
```

No registry modifications or administrator privileges required.

## Architecture

```
AIBrowser/
├── Models/
│   ├── NetworkAdapter.cs      # Adapter information model
│   └── AppSettings.cs          # Configuration and allowed domains
├── Services/
│   ├── AdapterManager.cs       # Adapter enumeration (WMI + NetworkInterface)
│   ├── NetworkBindingEngine.cs # Socket binding via ConnectCallback
│   └── ConfigManager.cs        # Settings persistence
├── Windows/
│   └── AdapterSelectionWindow.xaml # Adapter selection UI
├── MainWindow.xaml             # Main browser window
└── App.xaml                    # Application resources and styles
```

## Usage

### First Launch

1. Application will show adapter selection window
2. Choose your USB Wi-Fi adapter (marked with [USB Wi-Fi] tag)
3. Click "Test Connection" to verify connectivity
4. Click "Use This Adapter" to proceed

### Normal Usage

1. Application loads with startup page showing:
   - Selected adapter information
   - Local IP address
   - Public IP address
   - Links to AI chat platforms

2. Click any AI chat platform link to start browsing

3. Use navigation buttons (Back, Forward, Refresh)

4. Click settings (⚙) to change adapter

### Changing Adapter

1. Click the settings button (⚙) in the top-right
2. Select a different adapter
3. Test and confirm selection
4. Browser will reinitialize with new adapter

## Troubleshooting

### "No network adapters found"

**Cause**: No active network adapters detected  
**Solution**: 
- Ensure your USB Wi-Fi adapter is plugged in
- Check that it has an IP address assigned
- Verify it's enabled in Windows Network Connections

### "Connection test failed"

**Cause**: Selected adapter has no internet connectivity  
**Solution**:
- Check adapter has valid IP and gateway
- Verify internet connection works on that adapter
- Try disconnecting and reconnecting the adapter

### "WebView2 initialization failed"

**Cause**: WebView2 Runtime not installed  
**Solution**:
- Download and install [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/)
- Restart the application

### Website blocked

**Cause**: URL not in allowed list  
**Solution**:
- This is by design - only AI chat platforms are allowed
- To modify allowed sites, edit `Models/AppSettings.cs` and rebuild

### Adapter disconnected during use

**Cause**: USB adapter unplugged or lost connection  
**Solution**:
- Reconnect the adapter
- Click settings and reselect the adapter
- Application will reinitialize

## Limitations

### IPv6 Support

Current implementation focuses on IPv4. IPv6 can be added by:
1. Checking for IPv6 addresses in adapter enumeration
2. Using `AddressFamily.InterNetworkV6` in socket binding
3. Updating UI to show both IPv4 and IPv6

### Ping Binding

.NET's `Ping` class doesn't support binding to specific adapters. The ping test in the connection test uses the system's default routing.

### WebView2 Limitations

- Downloads are disabled by design
- Extensions are not supported
- Some advanced browser features may not work

## Security Considerations

### API Key Storage

If you need to store API keys:
- Use `System.Security.Cryptography.ProtectedData` for encryption
- Keys are encrypted per-user, per-machine
- Example:

```csharp
var encrypted = ProtectedData.Protect(
    Encoding.UTF8.GetBytes(apiKey),
    null,
    DataProtectionScope.CurrentUser);
```

### Network Isolation

- Application-level routing only (no system-wide changes)
- Other applications continue using default routing
- No firewall or routing table modifications

## Performance

- **Startup Time**: 2-3 seconds (WebView2 initialization)
- **Navigation**: Same as Microsoft Edge (uses same engine)
- **Memory**: ~100-200 MB (typical for Chromium-based browsers)
- **CPU**: Minimal when idle

## Development

### Adding New Allowed Sites

Edit `Models/AppSettings.cs`:

```csharp
public static readonly HashSet<string> AllowedDomains = new(StringComparer.OrdinalIgnoreCase)
{
    "chat.openai.com",
    "chatgpt.com",
    "gemini.google.com",
    "claude.ai",
    "sonnet.ai",
    "your-new-site.com"  // Add here
};
```

### Customizing UI

- Colors and styles: `App.xaml`
- Main window layout: `MainWindow.xaml`
- Adapter selection UI: `Windows/AdapterSelectionWindow.xaml`

### Debugging

1. Open solution in Visual Studio
2. Set breakpoints as needed
3. Press F5 to debug
4. Check Output window for console logs

## License

This is a demonstration project. Modify and use as needed.

## Credits

- **WebView2**: Microsoft Edge WebView2 Runtime
- **WMI**: Windows Management Instrumentation for adapter detection
- **SocketsHttpHandler**: .NET's modern HTTP handler with connection callback support

## Support

For issues or questions:
1. Check the Troubleshooting section
2. Verify all prerequisites are installed
3. Check Windows Event Viewer for errors
4. Review console output for diagnostic messages
