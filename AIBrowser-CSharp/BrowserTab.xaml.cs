using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Web.WebView2.Core;
using AIBrowser.Models;

namespace AIBrowser
{
    public partial class BrowserTab : UserControl
    {
        private NetworkAdapter _adapter;
        private string _publicIp;
        private double _zoomFactor = 1.0;
        private Microsoft.Web.WebView2.Wpf.WebView2 WebView;

        public BrowserTab()
        {
            InitializeComponent();
            
            WebView = new Microsoft.Web.WebView2.Wpf.WebView2();
            WebViewContainer.Child = WebView;
        }

        public async Task Initialize(NetworkAdapter adapter, string publicIp)
        {
            _adapter = adapter;
            _publicIp = publicIp;

            try
            {
                LoadingOverlay.Visibility = Visibility.Visible;
                LoadingText.Text = $"Loading via {adapter.DisplayName ?? adapter.Name}";

                await WebView.EnsureCoreWebView2Async(null);

                // Configure WebView2
                WebView.CoreWebView2.Settings.AreDefaultContextMenusEnabled = true;
                WebView.CoreWebView2.Settings.AreDevToolsEnabled = true;

                WebView.CoreWebView2.NavigationStarting += CoreWebView2_NavigationStarting;
                WebView.CoreWebView2.SourceChanged += CoreWebView2_SourceChanged;
                
                // Show startup page
                await ShowStartupPage();

                LoadingOverlay.Visibility = Visibility.Collapsed;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to initialize tab: {ex.Message}");
            }
        }

        private void CoreWebView2_NavigationStarting(object? sender, CoreWebView2NavigationStartingEventArgs e)
        {
            // Allow all navigation
        }

        private void CoreWebView2_SourceChanged(object? sender, CoreWebView2SourceChangedEventArgs e)
        {
            // Update UI if needed
        }

        private async Task ShowStartupPage()
        {
            if (_adapter == null) return;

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
                <div class='info-value'>{_adapter.Description}</div>
                <div style='margin-top: 8px;'>
                    <span class='status'>✓ Connected</span>
                </div>
            </div>
            <div class='info-card'>
                <div class='info-label'>Local IP Address</div>
                <div class='info-value'>{_adapter.IPv4Address}</div>
            </div>
            <div class='info-card'>
                <div class='info-label'>Public IP Address</div>
                <div class='info-value'>{_publicIp}</div>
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
            </div>
        </div>
    </div>
</body>
</html>";

            WebView.NavigateToString(html);
            await Task.CompletedTask;
        }

        // Header Actions
        private void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            WebView.Reload();
        }

        private void MenuButton_Click(object sender, RoutedEventArgs e)
        {
            MenuPopup.IsOpen = !MenuPopup.IsOpen;
        }

        // Zoom Logic
        private void ZoomOut_Click(object sender, RoutedEventArgs e)
        {
            if (_zoomFactor > 0.25)
            {
                _zoomFactor -= 0.1;
                UpdateZoom();
            }
        }

        private void ZoomIn_Click(object sender, RoutedEventArgs e)
        {
            if (_zoomFactor < 5.0)
            {
                _zoomFactor += 0.1;
                UpdateZoom();
            }
        }

        private void UpdateZoom()
        {
            WebView.ZoomFactor = _zoomFactor;
            ZoomLevelText.Text = $"{Math.Round(_zoomFactor * 100)}%";
        }

        // Search Logic
        private void SearchPage_Click(object sender, RoutedEventArgs e)
        {
            MenuPopup.IsOpen = false;
            SearchBar.Visibility = Visibility.Visible;
            SearchBox.Focus();
        }

        private void CloseSearch_Click(object sender, RoutedEventArgs e)
        {
            SearchBar.Visibility = Visibility.Collapsed;
            // Clear selection
            WebView.CoreWebView2.ExecuteScriptAsync("window.getSelection().removeAllRanges();");
        }

        private void SearchBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                PerformSearch(SearchBox.Text, true);
            }
        }

        private void SearchNext_Click(object sender, RoutedEventArgs e)
        {
            PerformSearch(SearchBox.Text, true);
        }

        private void SearchPrev_Click(object sender, RoutedEventArgs e)
        {
            PerformSearch(SearchBox.Text, false);
        }

        private async void PerformSearch(string text, bool forward)
        {
            if (string.IsNullOrEmpty(text)) return;
            
            // window.find(aString, aCaseSensitive, aBackwards, aWrapAround, aWholeWord, aSearchInFrames, aShowDialog)
            string script = $"window.find('{text}', false, {!forward}, true, false, true, false)";
            await WebView.CoreWebView2.ExecuteScriptAsync(script);
        }
    }
}
