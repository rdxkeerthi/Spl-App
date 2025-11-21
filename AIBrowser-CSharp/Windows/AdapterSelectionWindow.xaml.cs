using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Data;
using AIBrowser.Models;
using AIBrowser.Services;

namespace AIBrowser.Windows
{
    public partial class AdapterSelectionWindow : Window
    {
        private readonly AdapterManager _adapterManager;
        private readonly ConfigManager _configManager;
        private readonly NetworkBindingEngine _testEngine;
        private List<NetworkAdapter> _adapters = new();

        public NetworkAdapter? SelectedAdapter { get; private set; }

        public AdapterSelectionWindow(AdapterManager adapterManager, ConfigManager configManager)
        {
            InitializeComponent();

            _adapterManager = adapterManager;
            _configManager = configManager;
            _testEngine = new NetworkBindingEngine();

            Loaded += AdapterSelectionWindow_Loaded;
        }

        private void AdapterSelectionWindow_Loaded(object sender, RoutedEventArgs e)
        {
            LoadAdapters();
        }

        private void LoadAdapters()
        {
            _adapters = _adapterManager.EnumerateAdapters();

            if (_adapters.Count == 0)
            {
                MessageBox.Show(
                    "No network adapters found. Please check your network connections.",
                    "No Adapters",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                DialogResult = false;
                Close();
                return;
            }

            AdapterListBox.ItemsSource = _adapters;

            // Pre-select USB Wi-Fi adapter if available
            var usbAdapter = _adapters.FirstOrDefault(a => a.IsUsb && a.IsActive);
            if (usbAdapter != null)
            {
                AdapterListBox.SelectedItem = usbAdapter;
            }
        }

        private void AdapterListBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            var selected = AdapterListBox.SelectedItem as NetworkAdapter;
            TestButton.IsEnabled = selected != null && selected.IsActive;
            SelectButton.IsEnabled = selected != null && selected.IsActive;
            TestResultsPanel.Visibility = Visibility.Collapsed;
        }

        private async void TestButton_Click(object sender, RoutedEventArgs e)
        {
            var adapter = AdapterListBox.SelectedItem as NetworkAdapter;
            if (adapter == null)
                return;

            TestButton.IsEnabled = false;
            TestButton.Content = "Testing...";
            TestResultsPanel.Visibility = Visibility.Visible;
            TestResultsText.Text = "Running connection test...";

            try
            {
                _testEngine.SelectedAdapter = adapter;

                // Test connection
                var publicIp = await _testEngine.TestConnectionAsync();

                // Test ping
                var pingSuccess = await _testEngine.PingAsync("8.8.8.8");

                TestResultsText.Text = $"✓ Connection successful!\n" +
                                      $"Public IP: {publicIp}\n" +
                                      $"Ping to 8.8.8.8: {(pingSuccess ? "Success" : "Failed")}";
            }
            catch (Exception ex)
            {
                TestResultsText.Text = $"✗ Connection test failed:\n{ex.Message}";
            }
            finally
            {
                TestButton.IsEnabled = true;
                TestButton.Content = "Test Connection";
            }
        }

        private void SelectButton_Click(object sender, RoutedEventArgs e)
        {
            var adapter = AdapterListBox.SelectedItem as NetworkAdapter;
            if (adapter == null || !adapter.IsActive)
            {
                MessageBox.Show(
                    "Please select an active network adapter.",
                    "Invalid Selection",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            // For Wi-Fi adapters, show network selection
            if (adapter.IsUsb || adapter.Description.ToLower().Contains("wi-fi") || adapter.Description.ToLower().Contains("wireless"))
            {
                try
                {
                    var networkWindow = new NetworkSelectionWindow(adapter.InterfaceGuid, adapter.DisplayName);
                    networkWindow.Owner = this;

                    if (networkWindow.ShowDialog() == true && networkWindow.NetworkConnected)
                    {
                        // Network connected successfully
                        SelectedAdapter = adapter;
                        _configManager.SaveSelectedAdapter(adapter);
                        DialogResult = true;
                        Close();
                    }
                    // If dialog was cancelled, stay on adapter selection
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        $"Unable to scan Wi-Fi networks:\n\n{ex.Message}\n\n" +
                        "You can still use this adapter if it's already connected to a network.",
                        "Wi-Fi Scan Error",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);

                    // Ask if user wants to proceed anyway
                    var result = MessageBox.Show(
                        "Do you want to use this adapter with its current connection?",
                        "Use Current Connection",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Question);

                    if (result == MessageBoxResult.Yes)
                    {
                        SelectedAdapter = adapter;
                        _configManager.SaveSelectedAdapter(adapter);
                        DialogResult = true;
                        Close();
                    }
                }
            }
            else
            {
                // For Ethernet adapters, no network selection needed
                SelectedAdapter = adapter;
                _configManager.SaveSelectedAdapter(adapter);
                DialogResult = true;
                Close();
            }
        }

        protected override void OnClosed(EventArgs e)
        {
            _testEngine?.Dispose();
            base.OnClosed(e);
        }
    }

    // Value Converters
    public class BoolToIconConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isUsb)
            {
                return isUsb ? "📡" : "🌐";
            }
            return "🌐";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class BoolToStatusColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isActive)
            {
                return isActive ? 
                    new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(16, 185, 129)) : 
                    new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(239, 68, 68));
            }
            return new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(156, 163, 175));
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
