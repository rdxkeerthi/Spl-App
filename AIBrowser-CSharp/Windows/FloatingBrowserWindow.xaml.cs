using System;
using System.Windows;
using System.Windows.Input;
using Microsoft.Web.WebView2.Core;
using AIBrowser.Services;
using AIBrowser.Models;
using System.Threading.Tasks;

namespace AIBrowser.Windows
{
    public partial class FloatingBrowserWindow : Window
    {
        private NetworkIsolationEngine _isolationEngine;
        private DongleMonitor _dongleMonitor;
        private NetworkAdapter _boundAdapter;
        private bool _isInitialized = false;

        public FloatingBrowserWindow()
        {
            InitializeComponent();
            Loaded += FloatingBrowserWindow_Loaded;
        }

        private async void FloatingBrowserWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await InitializeAsync();
        }

        private async Task InitializeAsync()
        {
            try
            {
                LoadingStatus.Text = "Detecting USB dongle...";

                // Initialize network isolation engine
                _isolationEngine = new NetworkIsolationEngine();

                // Detect USB adapter
                _boundAdapter = _isolationEngine.DetectUSBAdapter();

                if (_boundAdapter == null)
                {
                    ShowError("USB Wi-Fi dongle not detected.\n\nPlease ensure:\n" +
                             "1. Dongle is plugged into USB port\n" +
                             "2. Dongle has obtained an IP address\n" +
                             "3. Dongle is enabled in Network Connections");
                    Close();
                    return;
                }

                LoadingStatus.Text = $"Binding to {_boundAdapter.Description}...";

                // Bind to adapter
                _isolationEngine.BindToAdapter(_boundAdapter);

                // Update status banner
                UpdateStatusBanner(true);
                AdapterText.Text = $"📡 Adapter: {_boundAdapter.Description} ({_boundAdapter.IPv4Address})";

                // Start dongle monitoring
                _dongleMonitor = new DongleMonitor(_isolationEngine);
                _dongleMonitor.DongleDisconnected += DongleMonitor_DongleDisconnected;
                _dongleMonitor.StartMonitoring(_boundAdapter);

                LoadingStatus.Text = "Initializing browser...";

                // Initialize WebView2
                await InitializeWebView2Async();

                // Hide loading overlay
                LoadingOverlay.Visibility = Visibility.Collapsed;

                _isInitialized = true;
            }
            catch (Exception ex)
            {
                ShowError($"Initialization failed: {ex.Message}");
                Close();
            }
        }

        private async Task InitializeWebView2Async()
        {
            try
            {
                var env = await CoreWebView2Environment.CreateAsync(null, null, new CoreWebView2EnvironmentOptions
                {
                    // AdditionalBrowserArguments = $"--proxy-server=127.0.0.1:{_isolationEngine.ProxyPort}"
                });

                await WebView.EnsureCoreWebView2Async(env);

                // Configure WebView2
                WebView.CoreWebView2.Settings.AreDefaultContextMenusEnabled = true;
                WebView.CoreWebView2.Settings.AreDevToolsEnabled = false;
                WebView.CoreWebView2.Settings.IsStatusBarEnabled = false;
                WebView.CoreWebView2.Settings.AreDefaultScriptDialogsEnabled = true;

                // Hook navigation events for URL filtering
                WebView.CoreWebView2.NavigationStarting += CoreWebView2_NavigationStarting;
                WebView.CoreWebView2.NavigationCompleted += CoreWebView2_NavigationCompleted;

                // Update navigation buttons
                WebView.CoreWebView2.HistoryChanged += (s, e) => UpdateNavigationButtons();

                // Navigate to default page
                WebView.CoreWebView2.Navigate("https://chat.openai.com");
            }
            catch (Exception ex)
            {
                throw new Exception($"WebView2 initialization failed: {ex.Message}", ex);
            }
        }

        private void CoreWebView2_NavigationStarting(object sender, CoreWebView2NavigationStartingEventArgs e)
        {
            // Update URL bar
            UrlTextBox.Text = e.Uri;

            // URL filtering - only allow AI chat sites
            if (!IsUrlAllowed(e.Uri))
            {
                e.Cancel = true;
                ShowBlockedPage(e.Uri);
            }
        }

        private void CoreWebView2_NavigationCompleted(object sender, CoreWebView2NavigationCompletedEventArgs e)
        {
            UpdateNavigationButtons();
        }

        private bool IsUrlAllowed(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
                return false;

            try
            {
                var uri = new Uri(url);
                var host = uri.Host.ToLowerInvariant();

                // Allowed AI chat domains
                string[] allowedDomains = new[]
                {
                    "chat.openai.com",
                    "chatgpt.com",
                    "gemini.google.com",
                    "claude.ai",
                    "comet.ai",
                    "api.ipify.org" // For IP detection
                };

                foreach (var domain in allowedDomains)
                {
                    if (host == domain || host.EndsWith("." + domain))
                        return true;
                }

                return false;
            }
            catch
            {
                return false;
            }
        }

        private void ShowBlockedPage(string blockedUrl)
        {
            string html = $@"
<!DOCTYPE html>
<html>
<head>
    <title>Access Blocked</title>
    <style>
        body {{
            font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif;
            background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
            color: white;
            display: flex;
            justify-content: center;
            align-items: center;
            height: 100vh;
            margin: 0;
        }}
        .container {{
            text-align: center;
            padding: 40px;
            background: rgba(255,255,255,0.1);
            border-radius: 20px;
            backdrop-filter: blur(10px);
        }}
        h1 {{ font-size: 48px; margin: 0; }}
        p {{ font-size: 18px; margin: 20px 0; }}
        .url {{ 
            background: rgba(0,0,0,0.2); 
            padding: 10px; 
            border-radius: 5px; 
            word-break: break-all;
            font-family: monospace;
        }}
        .allowed {{
            margin-top: 30px;
            text-align: left;
            display: inline-block;
        }}
        .allowed a {{
            color: #FFD700;
            text-decoration: none;
            display: block;
            margin: 5px 0;
        }}
    </style>
</head>
<body>
    <div class='container'>
        <h1>🚫 Access Blocked</h1>
        <p>This website is not allowed in AI Browser.</p>
        <div class='url'>{blockedUrl}</div>
        <div class='allowed'>
            <p><strong>Allowed websites:</strong></p>
            <a href='https://chat.openai.com'>ChatGPT</a>
            <a href='https://gemini.google.com'>Gemini</a>
            <a href='https://claude.ai'>Claude</a>
            <a href='https://comet.ai'>Comet</a>
        </div>
    </div>
</body>
</html>";

            WebView.CoreWebView2.NavigateToString(html);
        }

        private void UpdateNavigationButtons()
        {
            if (WebView.CoreWebView2 != null)
            {
                BackButton.IsEnabled = WebView.CoreWebView2.CanGoBack;
                ForwardButton.IsEnabled = WebView.CoreWebView2.CanGoForward;
            }
        }

        private void UpdateStatusBanner(bool connected)
        {
            if (connected)
            {
                StatusBanner.Background = (System.Windows.Media.Brush)FindResource("StatusConnectedBrush");
                StatusText.Text = "🔌 USB Dongle: Connected";
            }
            else
            {
                StatusBanner.Background = (System.Windows.Media.Brush)FindResource("StatusDisconnectedBrush");
                StatusText.Text = "⚠️ USB Dongle: Disconnected";
            }
        }

        private void DongleMonitor_DongleDisconnected(object sender, EventArgs e)
        {
            Dispatcher.Invoke(() =>
            {
                UpdateStatusBanner(false);
                AdapterText.Text = "📡 Adapter: Disconnected - Closing in 5 seconds...";

                // Auto-close after 5 seconds
                Task.Delay(5000).ContinueWith(_ =>
                {
                    Dispatcher.Invoke(() =>
                    {
                        MessageBox.Show("USB dongle disconnected. AI Browser will now close.",
                            "Dongle Disconnected", MessageBoxButton.OK, MessageBoxImage.Warning);
                        Close();
                    });
                });
            });
        }

        private void ShowError(string message)
        {
            MessageBox.Show(message, "AI Browser Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }

        // Event Handlers
        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 1)
                DragMove();
        }

        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            if (WebView.CoreWebView2?.CanGoBack == true)
                WebView.CoreWebView2.GoBack();
        }

        private void ForwardButton_Click(object sender, RoutedEventArgs e)
        {
            if (WebView.CoreWebView2?.CanGoForward == true)
                WebView.CoreWebView2.GoForward();
        }

        private void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            WebView.CoreWebView2?.Reload();
        }

        private void UrlTextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                string url = UrlTextBox.Text.Trim();
                
                if (!url.StartsWith("http://") && !url.StartsWith("https://"))
                    url = "https://" + url;

                WebView.CoreWebView2?.Navigate(url);
            }
        }

        protected override void OnClosed(EventArgs e)
        {
            _dongleMonitor?.Dispose();
            _isolationEngine?.Dispose();
            base.OnClosed(e);
        }
    }
}
