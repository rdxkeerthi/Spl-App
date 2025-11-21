using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using AIBrowser.Models;
using AIBrowser.Services;

namespace AIBrowser.Windows
{
    public partial class NetworkSelectionWindow : Window
    {
        private readonly WiFiNetworkManager _wifiManager;
        private readonly Guid _interfaceGuid;
        private readonly string _adapterName;
        private List<WiFiNetwork> _networks = new();
        private WiFiNetwork? _selectedNetwork;

        public bool NetworkConnected { get; private set; }

        public NetworkSelectionWindow(Guid interfaceGuid, string adapterName)
        {
            InitializeComponent();

            _interfaceGuid = interfaceGuid;
            _adapterName = adapterName;
            _wifiManager = new WiFiNetworkManager();

            AdapterNameText.Text = $"Available networks on {adapterName}";

            Loaded += NetworkSelectionWindow_Loaded;
        }

        private async void NetworkSelectionWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await ScanNetworksAsync();
        }

        private async Task ScanNetworksAsync()
        {
            try
            {
                LoadingOverlay.Visibility = Visibility.Visible;
                NetworkListBox.IsEnabled = false;
                RefreshButton.IsEnabled = false;

                _networks = await _wifiManager.ScanNetworksAsync(_interfaceGuid);

                NetworkListBox.ItemsSource = _networks;

                if (_networks.Count == 0)
                {
                    MessageBox.Show(
                        "No Wi-Fi networks found.\n\nPlease ensure:\n" +
                        "• Wi-Fi is enabled\n" +
                        "• You are in range of a Wi-Fi network\n" +
                        "• The adapter is working correctly",
                        "No Networks Found",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }
                else
                {
                    // Auto-select connected network
                    var connectedNetwork = _networks.FirstOrDefault(n => n.IsConnected);
                    if (connectedNetwork != null)
                    {
                        NetworkListBox.SelectedItem = connectedNetwork;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Failed to scan for networks:\n\n{ex.Message}",
                    "Scan Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            finally
            {
                LoadingOverlay.Visibility = Visibility.Collapsed;
                NetworkListBox.IsEnabled = true;
                RefreshButton.IsEnabled = true;
            }
        }

        private void NetworkListBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            _selectedNetwork = NetworkListBox.SelectedItem as WiFiNetwork;

            if (_selectedNetwork != null)
            {
                ConnectButton.IsEnabled = true;

                // Show password panel for secured networks
                if (_selectedNetwork.RequiresPassword && !_selectedNetwork.IsConnected)
                {
                    PasswordPanel.Visibility = Visibility.Visible;
                    PasswordBox.Focus();
                }
                else
                {
                    PasswordPanel.Visibility = Visibility.Collapsed;
                }
            }
            else
            {
                ConnectButton.IsEnabled = false;
                PasswordPanel.Visibility = Visibility.Collapsed;
            }
        }

        private async void ConnectButton_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedNetwork == null)
                return;

            // If already connected, just close
            if (_selectedNetwork.IsConnected)
            {
                NetworkConnected = true;
                DialogResult = true;
                Close();
                return;
            }

            // Get password if required
            string password = "";
            if (_selectedNetwork.RequiresPassword)
            {
                password = PasswordBox.Password;
                if (string.IsNullOrWhiteSpace(password))
                {
                    MessageBox.Show(
                        "Please enter the network password.",
                        "Password Required",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    PasswordBox.Focus();
                    return;
                }
            }

            // Connect to network
            ConnectButton.IsEnabled = false;
            ConnectButton.Content = "Connecting...";

            try
            {
                var success = await _wifiManager.ConnectToNetworkAsync(
                    _interfaceGuid,
                    _selectedNetwork.SSID,
                    password);

                if (success)
                {
                    // Wait a moment for connection to establish
                    await Task.Delay(2000);

                    MessageBox.Show(
                        $"Successfully connected to {_selectedNetwork.SSID}!",
                        "Connected",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);

                    NetworkConnected = true;
                    DialogResult = true;
                    Close();
                }
                else
                {
                    MessageBox.Show(
                        $"Failed to connect to {_selectedNetwork.SSID}.\n\n" +
                        "Please check:\n" +
                        "• The password is correct\n" +
                        "• The network is in range\n" +
                        "• The adapter supports this network type",
                        "Connection Failed",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);

                    PasswordBox.Clear();
                    PasswordBox.Focus();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Error connecting to network:\n\n{ex.Message}",
                    "Connection Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            finally
            {
                ConnectButton.IsEnabled = true;
                ConnectButton.Content = "Connect";
            }
        }

        private async void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            await ScanNetworksAsync();
        }

        private void SkipButton_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show(
                "Skip network selection and use the adapter's current connection?\n\n" +
                "The adapter must already be connected to a network for the browser to work.",
                "Skip Network Selection",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                NetworkConnected = true;
                DialogResult = true;
                Close();
            }
        }

        private void PasswordBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                ConnectButton_Click(sender, e);
            }
        }

        protected override void OnClosed(EventArgs e)
        {
            _wifiManager?.Dispose();
            base.OnClosed(e);
        }
    }
}
