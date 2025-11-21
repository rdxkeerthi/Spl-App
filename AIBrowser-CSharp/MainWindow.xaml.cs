using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using Microsoft.Web.WebView2.Core;
using AIBrowser.Models;
using AIBrowser.Services;
using AIBrowser.Windows;

namespace AIBrowser
{
    public partial class MainWindow : Window
    {
        private readonly AdapterManager _adapterManager;
        private readonly ConfigManager _configManager;
        private readonly NetworkBindingEngine _bindingEngine;
        private NetworkAdapter? _selectedAdapter;
        private bool _isInitialized = false;

        public MainWindow()
        {
            InitializeComponent();

            _adapterManager = new AdapterManager();
            _configManager = new ConfigManager();
            _bindingEngine = new NetworkBindingEngine();

            Loaded += MainWindow_Loaded;
        }

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            // Check if adapter is already selected
            var lastAdapterName = _configManager.GetLastSelectedAdapterName();

            if (string.IsNullOrWhiteSpace(lastAdapterName))
            {
                // No adapter selected, show selection window
                ShowAdapterSelection();
            }
            else
            {
                // Try to use last selected adapter
                var adapters = _adapterManager.EnumerateAdapters();
                _selectedAdapter = adapters.Find(a => a.Name == lastAdapterName);

                if (_selectedAdapter == null || !_selectedAdapter.IsActive)
                {
                    ShowStatusBanner("Previous adapter not available. Please select an adapter.", true);
                    ShowAdapterSelection();
                }
                else
                {
                    await InitializeWithAdapter(_selectedAdapter);
                }
            }
        }

        private async Task InitializeWithAdapter(NetworkAdapter adapter)
        {
            try
            {
                LoadingText.Text = $"Connecting through {adapter.DisplayName}...";

                _selectedAdapter = adapter;
                _bindingEngine.SelectedAdapter = adapter;

                // Initialize WebView2
                await InitializeWebView2();

                // Test connection
                LoadingText.Text = "Testing connection...";
                var publicIp = await _bindingEngine.TestConnectionAsync();

                // Show startup page
                await ShowStartupPage(adapter, publicIp);

                LoadingOverlay.Visibility = Visibility.Collapsed;
                _isInitialized = true;

                ShowStatusBanner($"Connected through {adapter.DisplayName} (Public IP: {publicIp})", false);
            }
            catch (Exception ex)
            {
                LoadingOverlay.Visibility = Visibility.Collapsed;
                
                var result = MessageBox.Show(
                    $"Failed to initialize browser:\n\n{ex.Message}\n\nWould you like to try selecting a different network adapter?",
                    "Initialization Error",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Error);
                
                if (result == MessageBoxResult.Yes)
                {
                    ShowAdapterSelection();
                }
                else
                {
                    Close();
                }
            }
        }

        private async Task InitializeWebView2()
        {
            try
            {
                // Initialize WebView2 with default environment
                await WebView.EnsureCoreWebView2Async(null);

                // Hook navigation events
                WebView.CoreWebView2.NavigationStarting += CoreWebView2_NavigationStarting;
                WebView.CoreWebView2.SourceChanged += CoreWebView2_SourceChanged;

                // Enable downloads for normal browser usage
                WebView.CoreWebView2.DownloadStarting += (s, e) =>
                {
                    // Allow downloads but show a notification
                    Dispatcher.Invoke(() => ShowStatusBanner("Download started...", false));
                };
                
                // Enable context menus and dev tools for normal browser experience
                WebView.CoreWebView2.Settings.AreDefaultContextMenusEnabled = true;
                WebView.CoreWebView2.Settings.AreDevToolsEnabled = true;
            }
            catch (Exception ex)
            {
                throw new Exception($"WebView2 initialization failed: {ex.Message}", ex);
            }
        }

        private void CoreWebView2_NavigationStarting(object? sender, CoreWebView2NavigationStartingEventArgs e)
        {
            // No URL filtering - allow all websites
            // Just update the UI if needed
        }

        private void CoreWebView2_SourceChanged(object? sender, CoreWebView2SourceChangedEventArgs e)
        {
            Dispatcher.Invoke(() =>
            {
                UrlTextBox.Text = WebView.Source?.ToString() ?? "";
                
                // Update navigation buttons
                BackButton.IsEnabled = WebView.CanGoBack;
                ForwardButton.IsEnabled = WebView.CanGoForward;
            });
        }


        private void GoButton_Click(object sender, RoutedEventArgs e)
        {
            NavigateToUrl(UrlTextBox.Text);
        }

        private void NavigateToUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return;

            // Add http:// if missing and not a special scheme
            if (!url.StartsWith("http://") && 
                !url.StartsWith("https://") && 
                !url.StartsWith("about:") && 
                !url.StartsWith("data:") &&
                !url.StartsWith("file:"))
            {
                // Check if it looks like a domain or a search query
                if (url.Contains(".") && !url.Contains(" "))
                {
                    url = "https://" + url;
                }
                else
                {
                    // Search with Google
                    url = $"https://www.google.com/search?q={Uri.EscapeDataString(url)}";
                }
            }

            try
            {
                WebView.CoreWebView2.Navigate(url);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Navigation failed: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task ShowStartupPage(NetworkAdapter adapter, string publicIp)
        {
            var html = $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8'>
    <title>AI Chat Browser</title>
    <style>
        * {{ margin: 0; padding: 0; box-sizing: border-box; }}
        body {{
            font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif;
            background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
            min-height: 100vh;
            display: flex;
            align-items: center;
            justify-content: center;
            padding: 20px;
        }}
        .container {{
            background: white;
            border-radius: 20px;
            padding: 48px;
            max-width: 800px;
            width: 100%;
            box-shadow: 0 20px 60px rgba(0,0,0,0.3);
        }}
        h1 {{
            font-size: 36px;
            color: #1a202c;
            margin-bottom: 12px;
            text-align: center;
        }}
        .subtitle {{
            font-size: 18px;
            color: #718096;
            text-align: center;
            margin-bottom: 40px;
        }}
        .info-grid {{
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(250px, 1fr));
            gap: 24px;
            margin-bottom: 40px;
        }}
        .info-card {{
            background: #f7fafc;
            border-radius: 12px;
            padding: 24px;
            border-left: 4px solid #667eea;
        }}
        .info-label {{
            font-size: 12px;
            color: #718096;
            text-transform: uppercase;
            letter-spacing: 0.5px;
            margin-bottom: 8px;
        }}
        .info-value {{
            font-size: 18px;
            color: #1a202c;
            font-weight: 600;
        }}
        .sites {{
            margin-top: 32px;
        }}
        .sites h2 {{
            font-size: 20px;
            color: #1a202c;
            margin-bottom: 16px;
        }}
        .site-grid {{
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(200px, 1fr));
            gap: 12px;
        }}
        .site-link {{
            display: block;
            background: #667eea;
            color: white;
            text-decoration: none;
            padding: 16px 24px;
            border-radius: 8px;
            text-align: center;
            font-weight: 500;
            transition: all 0.2s;
        }}
        .site-link:hover {{
            background: #5a67d8;
            transform: translateY(-2px);
            box-shadow: 0 4px 12px rgba(102, 126, 234, 0.4);
        }}
        .status {{
            display: inline-block;
            padding: 6px 12px;
            border-radius: 20px;
            font-size: 12px;
            font-weight: 600;
            background: #48bb78;
            color: white;
        }}
    </style>
</head>
<body>
    <div class='container'>
        <h1>🌐 AI Chat Browser</h1>
        <p class='subtitle'>Secure browser for AI chat platforms</p>
        
        <div class='info-grid'>
            <div class='info-card'>
                <div class='info-label'>Network Adapter</div>
                <div class='info-value'>{adapter.Description}</div>
                <div style='margin-top: 8px;'>
                    <span class='status'>✓ Connected</span>
                </div>
            </div>
            <div class='info-card'>
                <div class='info-label'>Local IP Address</div>
                <div class='info-value'>{adapter.IPv4Address}</div>
            </div>
            <div class='info-card'>
                <div class='info-label'>Public IP Address</div>
                <div class='info-value'>{publicIp}</div>
            </div>
            <div class='info-card'>
                <div class='info-label'>MAC Address</div>
                <div class='info-value'>{adapter.MacAddress}</div>
            </div>
        </div>

        <div class='sites'>
            <h2>Available AI Chat Platforms</h2>
            <div class='site-grid'>
                <a href='https://chatgpt.com' class='site-link'>ChatGPT</a>
                <a href='https://gemini.google.com' class='site-link'>Gemini</a>
                <a href='https://claude.ai' class='site-link'>Claude</a>
                <a href='https://perplexity.ai' class='site-link'>Perplexity</a>
                <a href='https://comet.com' class='site-link'>Comet AI</a>
                <a href='https://you.com' class='site-link'>You.com</a>
                <a href='https://poe.com' class='site-link'>Poe</a>
                <a href='https://chat.mistral.ai' class='site-link'>Mistral</a>
            </div>
        </div>
    </div>
</body>
</html>";

            WebView.NavigateToString(html);
            await Task.CompletedTask;
        }

        private void ShowBlockedPage(string blockedUrl)
        {
            var html = $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8'>
    <title>Access Blocked</title>
    <style>
        * {{ margin: 0; padding: 0; box-sizing: border-box; }}
        body {{
            font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif;
            background: #f7fafc;
            min-height: 100vh;
            display: flex;
            align-items: center;
            justify-content: center;
            padding: 20px;
        }}
        .container {{
            background: white;
            border-radius: 12px;
            padding: 48px;
            max-width: 600px;
            text-align: center;
            box-shadow: 0 4px 12px rgba(0,0,0,0.1);
        }}
        .icon {{
            font-size: 64px;
            margin-bottom: 24px;
        }}
        h1 {{
            font-size: 28px;
            color: #1a202c;
            margin-bottom: 16px;
        }}
        p {{
            font-size: 16px;
            color: #718096;
            margin-bottom: 12px;
        }}
        .url {{
            background: #f7fafc;
            padding: 12px;
            border-radius: 6px;
            color: #e53e3e;
            font-family: monospace;
            word-break: break-all;
            margin: 24px 0;
        }}
        .allowed-list {{
            text-align: left;
            margin-top: 32px;
            padding-top: 32px;
            border-top: 1px solid #e2e8f0;
        }}
        .allowed-list h2 {{
            font-size: 18px;
            color: #1a202c;
            margin-bottom: 12px;
        }}
        .allowed-list ul {{
            list-style: none;
        }}
        .allowed-list li {{
            padding: 8px 0;
            color: #48bb78;
        }}
        .allowed-list li:before {{
            content: '✓ ';
            margin-right: 8px;
        }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='icon'>🚫</div>
        <h1>Access Blocked</h1>
        <p>This browser only allows access to AI chat platforms.</p>
        <div class='url'>{blockedUrl}</div>
        <p>The requested website is not in the allowed list.</p>
        
        <div class='allowed-list'>
            <h2>Allowed Websites:</h2>
            <ul>
                <li>chat.openai.com</li>
                <li>chatgpt.com</li>
                <li>gemini.google.com</li>
                <li>claude.ai</li>
                <li>sonnet.ai</li>
            </ul>
        </div>
    </div>
</body>
</html>";

            WebView.NavigateToString(html);
        }

        private void ShowStatusBanner(string message, bool isError)
        {
            StatusMessage.Text = message;
            StatusBanner.Background = isError ? 
                (System.Windows.Media.Brush)FindResource("ErrorBrush") : 
                (System.Windows.Media.Brush)FindResource("AccentBrush");
            StatusBanner.Visibility = Visibility.Visible;

            if (!isError)
            {
                // Auto-hide success messages after 5 seconds
                Task.Delay(5000).ContinueWith(_ =>
                {
                    Dispatcher.Invoke(() => StatusBanner.Visibility = Visibility.Collapsed);
                });
            }
        }

        private void CloseStatusBanner_Click(object sender, RoutedEventArgs e)
        {
            StatusBanner.Visibility = Visibility.Collapsed;
        }

        private void ShowAdapterSelection()
        {
            var selectionWindow = new AdapterSelectionWindow(_adapterManager, _configManager);
            selectionWindow.Owner = this;

            if (selectionWindow.ShowDialog() == true && selectionWindow.SelectedAdapter != null)
            {
                _ = InitializeWithAdapter(selectionWindow.SelectedAdapter);
            }
            else if (!_isInitialized)
            {
                // No adapter selected and not initialized - close app
                Close();
            }
        }

        private async void HomeButton_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedAdapter != null)
            {
                // Get public IP again just to be safe, or reuse if stored
                // For now, just show the startup page again
                var publicIp = "Checking..."; 
                try 
                {
                    publicIp = await _bindingEngine.TestConnectionAsync();
                }
                catch {}
                
                await ShowStartupPage(_selectedAdapter, publicIp);
            }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            if (WebView.CanGoBack)
                WebView.GoBack();
        }

        private void ForwardButton_Click(object sender, RoutedEventArgs e)
        {
            if (WebView.CanGoForward)
                WebView.GoForward();
        }

        private void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            WebView.Reload();
        }

        private void SettingsButton_Click(object sender, RoutedEventArgs e)
        {
            ShowAdapterSelection();
        }

        private void UrlTextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                NavigateToUrl(UrlTextBox.Text);
            }
        }

        protected override void OnClosed(EventArgs e)
        {
            _bindingEngine?.Dispose();
            WebView?.Dispose();
            base.OnClosed(e);
        }
    }
}
