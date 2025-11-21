using System;
using System.Linq;
using System.Net;
using System.Text;
using System.Windows;
using UsbOnlyAIBrowser.Models;
using UsbOnlyAIBrowser.Services;

namespace UsbOnlyAIBrowser.Windows
{
    public partial class AdapterSelectionWindow : Window
    {
        private NetworkAdapterInfo? _selected;
        public NetworkAdapterInfo? SelectedAdapter => _selected;

        public AdapterSelectionWindow()
        {
            InitializeComponent();
            Loaded += AdapterSelectionWindow_Loaded;
            AdapterCombo.SelectionChanged += AdapterCombo_SelectionChanged;
            SaveBtn.Click += SaveBtn_Click;
            WifiBtn.Click += WifiBtn_Click;
        }

        private void AdapterSelectionWindow_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                var adapters = AdapterService.GetAllAdapters();
                AdapterCombo.ItemsSource = adapters;
                var settings = SettingsService.Load();
                var pre = adapters.FirstOrDefault(a => a.InterfaceIndex == settings.SelectedInterfaceIndex) ?? adapters.FirstOrDefault(a => a.IsUsbWifi) ?? adapters.FirstOrDefault();
                if (pre != null)
                {
                    AdapterCombo.SelectedItem = pre;
                }
                UpdateDetails();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Error");
            }
        }

        private void AdapterCombo_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            _selected = AdapterCombo.SelectedItem as NetworkAdapterInfo;
            UpdateDetails();
        }

        private void UpdateDetails()
        {
            var a = AdapterCombo.SelectedItem as NetworkAdapterInfo;
            if (a == null)
            {
                Details.Text = "No adapter selected.";
                return;
            }
            var sb = new StringBuilder();
            sb.AppendLine($"Name: {a.Name}");
            sb.AppendLine($"Description: {a.Description}");
            sb.AppendLine($"InterfaceIndex: {a.InterfaceIndex}");
            sb.AppendLine($"IPv4: {a.IPv4Address}");
            sb.AppendLine($"Gateway: {a.Gateway}");
            sb.AppendLine($"MAC: {a.MacAddress}");
            sb.AppendLine($"USB: {a.IsUsbWifi}");
            sb.AppendLine($"Internal Wi‑Fi: {a.IsInternalWifi}");
            if (a.DnsServers.Count > 0)
            {
                sb.AppendLine($"DNS: {string.Join(", ", a.DnsServers)}");
            }
            Details.Text = sb.ToString();
        }

        private void SaveBtn_Click(object sender, RoutedEventArgs e)
        {
            var a = AdapterCombo.SelectedItem as NetworkAdapterInfo;
            if (a == null)
            {
                MessageBox.Show(this, "Select an adapter.", "Validation");
                return;
            }
            if (!a.IsUsbWifi)
            {
                if (MessageBox.Show(this, "The selected adapter does not look like a USB Wi‑Fi. Continue?", "Confirm", MessageBoxButton.YesNo) != MessageBoxResult.Yes)
                {
                    return;
                }
            }
            var s = SettingsService.Load();
            s.SelectedInterfaceIndex = a.InterfaceIndex;
            s.SelectedAdapterName = a.Name;
            s.SelectedIPv4 = a.IPv4Address?.ToString();
            SettingsService.Save(s);
            DialogResult = true;
        }

        private async void WifiBtn_Click(object sender, RoutedEventArgs e)
        {
            var a = AdapterCombo.SelectedItem as NetworkAdapterInfo;
            if (a == null)
            {
                MessageBox.Show(this, "Select a USB Wi‑Fi adapter first.");
                return;
            }
            try
            {
                var ifaceName = await WlanInterfaceResolver.ResolveInterfaceNameByMacAsync(a.MacAddress);
                if (string.IsNullOrEmpty(ifaceName))
                {
                    MessageBox.Show(this, "Could not locate WLAN interface for the selected adapter.");
                    return;
                }
                var w = new WiFiSelectionWindow(ifaceName) { Owner = this };
                if (w.ShowDialog() == true)
                {
                    // Refresh adapter details after connect
                    var preIndex = a.InterfaceIndex;
                    var list = AdapterService.GetAllAdapters();
                    var updated = list.FirstOrDefault(x => x.InterfaceIndex == preIndex) ?? list.FirstOrDefault(x => x.MacAddress == a.MacAddress);
                    if (updated != null)
                    {
                        _selected = updated;
                        AdapterCombo.ItemsSource = list;
                        AdapterCombo.SelectedItem = updated;
                        UpdateDetails();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Wi‑Fi");
            }
        }
    }
}
