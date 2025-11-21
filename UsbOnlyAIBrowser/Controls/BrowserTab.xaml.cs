using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using System;
using System.Threading.Tasks;
using System.Windows.Controls;
using UsbOnlyAIBrowser.Services;

namespace UsbOnlyAIBrowser.Controls
{
    public partial class BrowserTab : UserControl
    {
        public WebView2 Control => WebView;
        private CoreWebView2Environment? _env;

        public event EventHandler<string>? AddressChanged;

        public BrowserTab()
        {
            InitializeComponent();
        }

        public async Task InitializeAsync(CoreWebView2Environment env)
        {
            _env = env;
            Control.CreationProperties = new CoreWebView2CreationProperties
            {
                Language = System.Globalization.CultureInfo.CurrentUICulture.IetfLanguageTag
            };
            await Control.EnsureCoreWebView2Async(env);
            HookEvents();
        }

        private void HookEvents()
        {
            var core = Control.CoreWebView2;
            core.Settings.AreBrowserAcceleratorKeysEnabled = true;
            core.Settings.IsStatusBarEnabled = false;
            core.Settings.AreDefaultContextMenusEnabled = true;
            core.Settings.AreDevToolsEnabled = false;

            core.NavigationStarting += (s, e) =>
            {
                try
                {
                    var uri = new Uri(e.Uri);
                    if (!AllowedHosts.IsAllowed(uri.Host))
                    {
                        e.Cancel = true;
                        Control.CoreWebView2.NavigateToString("<html><body style='font-family:Segoe UI;background:#111;color:#eee;display:flex;align-items:center;justify-content:center;height:100vh'><div><h2>Blocked</h2><p>Only AI chat websites are allowed.</p></div></body></html>");
                        return;
                    }
                }
                catch { }
            };

            core.DownloadStarting += (s, e) =>
            {
                e.ResultFilePath = null;
                e.Handled = true; // Block downloads
            };

            core.SourceChanged += (s, e) =>
            {
                AddressChanged?.Invoke(this, Control.Source?.ToString() ?? string.Empty);
            };
        }

        public void Navigate(string url)
        {
            if (Control.CoreWebView2 == null) return;
            if (!url.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            {
                url = "https://" + url;
            }
            Control.CoreWebView2.Navigate(url);
        }

        public void NavigateToHtml(string html)
        {
            Control.CoreWebView2?.NavigateToString(html);
        }

        public void GoBack() { if (Control.CoreWebView2?.CanGoBack == true) Control.CoreWebView2.GoBack(); }
        public void GoForward() { if (Control.CoreWebView2?.CanGoForward == true) Control.CoreWebView2.GoForward(); }
        public void Reload() { Control.CoreWebView2?.Reload(); }
    }
}
