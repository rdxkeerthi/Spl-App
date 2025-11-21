using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using UsbOnlyAIBrowser.Models;
using UsbOnlyAIBrowser.Services;

namespace UsbOnlyAIBrowser.Windows
{
    public partial class WiFiSelectionWindow : Window
    {
        private readonly string _interfaceName;
        private List<WiFiNetwork> _all = new();

        public WiFiSelectionWindow(string interfaceName)
        {
            _interfaceName = interfaceName;
            InitializeComponent();
            Loaded += WiFiSelectionWindow_Loaded;
            RefreshBtn.Click += RefreshBtn_Click;
            ConnectBtn.Click += ConnectBtn_Click;
            FilterBox.TextChanged += FilterBox_TextChanged;
        }

        private async void WiFiSelectionWindow_Loaded(object sender, RoutedEventArgs e)
        {
            InterfaceLabel.Text = $"Wireless interface: {_interfaceName}";
            await RefreshAsync();
        }

        private async void RefreshBtn_Click(object sender, RoutedEventArgs e)
        {
            await RefreshAsync();
        }

        private async Task RefreshAsync()
        {
            try
            {
                _all = await WifiService.ScanAsync(_interfaceName);
                ApplyFilter();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Wi‑Fi Scan Error");
            }
        }

        private void ApplyFilter()
        {
            var f = (FilterBox.Text ?? string.Empty).Trim();
            IEnumerable<WiFiNetwork> view = _all;
            if (!string.IsNullOrEmpty(f))
            {
                view = view.Where(n => n.SSID.IndexOf(f, StringComparison.OrdinalIgnoreCase) >= 0);
            }
            NetworksList.ItemsSource = view.ToList();
        }

        private void FilterBox_TextChanged(object sender, TextChangedEventArgs e) => ApplyFilter();

        private async void ConnectBtn_Click(object sender, RoutedEventArgs e)
        {
            if (NetworksList.SelectedItem is not WiFiNetwork net)
            {
                MessageBox.Show(this, "Select a network.");
                return;
            }
            string? pwd = null;
            if (net.IsSecure)
            {
                pwd = PasswordBox.Password;
                if (string.IsNullOrEmpty(pwd))
                {
                    MessageBox.Show(this, "Enter Wi‑Fi password.");
                    return;
                }
            }
            try
            {
                var ok = await WifiService.ConnectAsync(_interfaceName, net.SSID, pwd);
                if (ok)
                {
                    MessageBox.Show(this, $"Connected to '{net.SSID}' on {_interfaceName}.");
                    DialogResult = true;
                }
                else
                {
                    MessageBox.Show(this, "Failed to connect. Check password and try again.");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Wi‑Fi Connect Error");
            }
        }
    }
}
