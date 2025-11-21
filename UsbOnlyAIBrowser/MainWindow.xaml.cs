using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Linq;
using System;
using System.IO;
using System.Net;
using Microsoft.Web.WebView2.Core;
using UsbOnlyAIBrowser.Models;
using UsbOnlyAIBrowser.Services;
using UsbOnlyAIBrowser.Controls;
using UsbOnlyAIBrowser.Windows;

namespace UsbOnlyAIBrowser;

public partial class MainWindow : Window
{
    private AppSettings _settings = null!;
    private ProxyEngine? _proxy;
    private NetworkMonitor? _monitor;
    private CoreWebView2Environment? _env;
    private IPAddress? _bindIp;
    private IPAddress? _dnsServer;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += MainWindow_Loaded;
        Closed += MainWindow_Closed;
    }

    private void MainWindow_Closed(object? sender, EventArgs e)
    {
        try { _monitor?.Dispose(); } catch { }
        try { _proxy?.Stop(); } catch { }
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        _settings = SettingsService.Load();

        NetworkAdapterInfo? adapter;
        var haveAdapter = TryLoadAdapter(out adapter);

        if (haveAdapter && adapter != null)
        {
            _bindIp = adapter.IPv4Address!;
            _dnsServer = adapter.DnsServers.FirstOrDefault();
            StartMonitor(adapter.InterfaceIndex);
            StartProxyWithFallback();
            await CreateWebViewEnvironmentSafeAsync();

            // Create first tab and diagnostics
            await CreateNewTabAsync("about:blank");
            await ShowDiagnosticsAsync(adapter);
        }
        else
        {
            // Stay open and guide the user to select adapter
            await CreateNewTabAsync(string.Empty);
            var tab = ActiveTab();
            tab?.NavigateToHtml("<html><body style='font-family:Segoe UI;background:#0e0e12;color:#e8e8f0;display:flex;align-items:center;justify-content:center;height:100vh'><div style='text-align:center'><h2>Select USB Wi‑Fi Adapter</h2><p>Click the gear button to choose your USB Wi‑Fi dongle and optionally connect to a Wi‑Fi network on that dongle.</p></div></body></html>");
            ErrorBanner.Visibility = Visibility.Visible;
        }
    }

    private void StartMonitor(int interfaceIndex)
    {
        _monitor?.Dispose();
        _monitor = new NetworkMonitor(interfaceIndex);
        _monitor.StatusChanged += (s, ok) =>
        {
            Dispatcher.Invoke(() =>
            {
                ErrorBanner.Visibility = ok ? Visibility.Collapsed : Visibility.Visible;
            });
        };
    }

    private bool TryLoadAdapter(out NetworkAdapterInfo? adapter)
    {
        adapter = null;
        try
        {
            var adapters = AdapterService.GetAllAdapters();
            adapter = adapters.FirstOrDefault(a => a.InterfaceIndex == _settings.SelectedInterfaceIndex)
                   ?? adapters.FirstOrDefault(a => a.IsUsbWifi)
                   ?? adapters.FirstOrDefault();
            if (adapter != null)
            {
                _settings.SelectedInterfaceIndex = adapter.InterfaceIndex;
                _settings.SelectedAdapterName = adapter.Name;
                _settings.SelectedIPv4 = adapter.IPv4Address?.ToString();
                SettingsService.Save(_settings);
            }
            return adapter != null;
        }
        catch { return false; }
    }

    private bool ShowAdapterDialog()
    {
        var dlg = new AdapterSelectionWindow { Owner = this };
        var res = dlg.ShowDialog();
        return res == true;
    }

    private bool StartProxyWithFallback()
    {
        if (_bindIp == null) return false;
        _proxy?.Stop();
        var startPort = _settings.ProxyPort > 0 ? _settings.ProxyPort : 8899;
        for (int p = startPort; p < startPort + 20; p++)
        {
            try
            {
                _proxy = new ProxyEngine(_bindIp, p, host => AllowedHosts.IsAllowed(host), _dnsServer);
                _proxy.Start();
                _settings.ProxyPort = p;
                SettingsService.Save(_settings);
                Logging.Info($"Proxy bound to {_bindIp}:{p}");
                return true;
            }
            catch (Exception ex)
            {
                Logging.Error($"Proxy bind failed on port {p}", ex);
            }
        }
        return false;
    }

    private async Task CreateWebViewEnvironmentSafeAsync()
    {
        if (_bindIp == null) return;
        try
        {
            var args = $"--proxy-server=http://{_bindIp}:{_settings.ProxyPort} --disable-features=msSmartScreenProtection";
            var userData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "UsbOnlyAIBrowser", "WebView2Data");
            Directory.CreateDirectory(userData);
            var options = new CoreWebView2EnvironmentOptions(args);
            _env = await CoreWebView2Environment.CreateAsync(null, userData, options);
        }
        catch (Exception ex)
        {
            Logging.Error("WebView2 environment creation failed", ex);
            MessageBox.Show(this, "WebView2 runtime may be missing. Please install Microsoft Edge WebView2 Runtime and retry.", "WebView2 Error");
        }
    }

    private async Task<BrowserTab> CreateNewTabAsync(string initialUrl)
    {
        var tab = new BrowserTab();
        var item = new TabItem { Header = "New Tab", Content = tab };
        Tabs.Items.Add(item);
        Tabs.SelectedItem = item;
        if (_env != null)
        {
            await tab.InitializeAsync(_env);
            tab.AddressChanged += (s, addr) => AddressBox.Text = addr;
            if (!string.IsNullOrWhiteSpace(initialUrl))
                tab.Navigate(initialUrl);
        }
        return tab;
    }

    private BrowserTab? ActiveTab()
    {
        if (Tabs.SelectedItem is TabItem ti)
            return ti.Content as BrowserTab;
        return null;
    }

    private async Task ShowDiagnosticsAsync(NetworkAdapterInfo a)
    {
        if (_bindIp == null) return;
        try
        {
            var tab = ActiveTab();
            if (tab == null) return;
            var http = NetworkBindingEngine.CreateBoundHttpClient(_bindIp, _dnsServer);
            string publicIp = "(failed)";
            try
            {
                publicIp = await http.GetStringAsync("https://api.ipify.org");
            }
            catch { }

            string tcpPing = "(failed)";
            try
            {
                var sock = await NetworkBindingEngine.ConnectBoundAsync("one.one.one.one", 53, _bindIp, null, _dnsServer);
                sock.Dispose();
                tcpPing = "OK";
            }
            catch { }

            string dnsTest = "(failed)";
            try
            {
                var dns = _dnsServer ?? IPAddress.Parse("8.8.8.8");
                var addrs = await DnsResolver.ResolveAAsync("chat.openai.com", dns, _bindIp);
                dnsTest = addrs.Length > 0 ? $"OK ({addrs[0]})" : "(failed)";
            }
            catch { }

            var html = $@"<html><body style='font-family:Segoe UI;background:#0e0e12;color:#e8e8f0;padding:24px'>
                <h2>Adapter Summary</h2>
                <div style='line-height:1.8'>
                <div><b>Selected adapter</b>: {a.Name}</div>
                <div><b>IPv4</b>: {a.IPv4Address}</div>
                <div><b>Gateway</b>: {a.Gateway}</div>
                <div><b>Public IP</b>: {publicIp}</div>
                <div><b>TCP Ping 1.1.1.1:53</b>: {tcpPing}</div>
                <div><b>DNS test</b>: {dnsTest}</div>
                </div>
                <p style='margin-top:18px;opacity:.8'>All browsing is restricted to AI chat domains and routed via the selected adapter through an in-app proxy.</p>
                </body></html>";
            tab.NavigateToHtml(html);
        }
        catch { }
    }

    private void BackBtn_Click(object sender, RoutedEventArgs e) => ActiveTab()?.GoBack();
    private void FwdBtn_Click(object sender, RoutedEventArgs e) => ActiveTab()?.GoForward();
    private void RefreshBtn_Click(object sender, RoutedEventArgs e) => ActiveTab()?.Reload();
    private void GoBtn_Click(object sender, RoutedEventArgs e)
    {
        var url = AddressBox.Text?.Trim() ?? string.Empty;
        ActiveTab()?.Navigate(url);
    }

    private void AddressBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            GoBtn_Click(sender, e);
        }
    }

    private async void NewTabBtn_Click(object sender, RoutedEventArgs e)
    {
        await CreateNewTabAsync("https://chat.openai.com");
    }

    private void OnChangeAdapter(object sender, RoutedEventArgs e)
    {
        if (new AdapterSelectionWindow { Owner = this }.ShowDialog() == true)
        {
            // Easiest and safest: restart to rebind proxy and environment
            var exe = Process.GetCurrentProcess().MainModule!.FileName!;
            Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true });
            Application.Current.Shutdown();
        }
    }
}