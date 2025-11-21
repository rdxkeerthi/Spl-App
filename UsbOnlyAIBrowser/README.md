# USB‑Only AI Browser (WPF + WebView2)

A Windows x64 desktop browser that routes all traffic strictly through a selected external USB Wi‑Fi adapter and restricts navigation to AI chat websites only.

- .NET: 8 (self‑contained, win‑x64)
- UI: WPF
- Engine: WebView2 (Evergreen runtime required)
- Per‑app routing via in‑app HTTP/HTTPS proxy bound to the selected adapter IP

## Allowed sites
- https://chat.openai.com
- https://chatgpt.com
- https://gemini.google.com
- https://claude.ai
- https://sonnet.ai

## Build
1. Requirements
   - .NET 8 SDK
   - Visual Studio 2022 (optional)
   - Microsoft Edge WebView2 Runtime (Evergreen). If missing, install from: https://developer.microsoft.com/microsoft-edge/webview2/

2. Build and publish
   - `dotnet publish -c Release -r win-x64 -p:PublishSingleFile=true -p:SelfContained=true UsbOnlyAIBrowser/UsbOnlyAIBrowser.csproj -o publish/win-x64`
   - Output: `publish/win-x64/UsbOnlyAIBrowser.exe`

## Run
- Launch `publish/win-x64/UsbOnlyAIBrowser.exe`
- On first run, click the gear button to open the adapter selection window.
- Select your USB Wi‑Fi dongle (marked with "USB Wi‑Fi") and Save. The app restarts to rebind.
- The startup page shows:
  - Selected adapter name
  - IPv4 / Gateway
  - Public IP (via api.ipify.org)
  - TCP ping and DNS test (performed only via the selected adapter)

## How routing is enforced
- The app starts a local HTTP/HTTPS proxy bound to the selected adapter IPv4. All upstream sockets are bound to that IP.
- WebView2 is launched with `--proxy-server=http://<AdapterIPv4>:<Port>` and a deny‑by‑default URL filter.
- HTTPS uses CONNECT tunneling through the proxy; DNS resolution is performed by a custom resolver that binds queries to the adapter IP and uses the adapter's DNS server.
- No OS routing tables are modified; enforcement is per‑application.

## Troubleshooting
- If you see a blank page or connection errors:
  - Ensure your USB Wi‑Fi has an IPv4 address and gateway.
  - Ensure the Edge WebView2 runtime is installed.
  - Click the error banner if shown and reselect the adapter.
- If your network has a captive portal, open one of the allowed domains and complete sign‑in there (if possible).

## Notes
- Downloads are blocked. No extensions.
- Changing the adapter triggers an app restart to ensure all connections are re‑bound.
