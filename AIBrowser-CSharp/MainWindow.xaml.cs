using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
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
        private string _currentPublicIp = "Unknown";

        public MainWindow()
        {
            InitializeComponent();

            _adapterManager = new AdapterManager();
            _configManager = new ConfigManager();
            _bindingEngine = new NetworkBindingEngine();

            Loaded += MainWindow_Loaded;

            UpdateWorkspaceContext();
        }

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            // Check if adapter is already selected
            var lastAdapterName = _configManager.GetLastSelectedAdapterName();

            if (string.IsNullOrWhiteSpace(lastAdapterName))
            {
                ShowAdapterSelection();
            }
            else
            {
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
                _selectedAdapter = adapter;
                _bindingEngine.SelectedAdapter = adapter;

                // Test connection once to get IP
                _currentPublicIp = await _bindingEngine.TestConnectionAsync();

                // Create first tab
                AddNewTab();

                _isInitialized = true;
                ShowStatusBanner($"Connected through {adapter.DisplayName} (Public IP: {_currentPublicIp})", false);
                UpdateWorkspaceContext();
            }
            catch (Exception ex)
            {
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

        private void AddNewTab()
        {
            if (_selectedAdapter == null) return;

            var tabIndex = BrowserTabs.Items.Count + 1;
            var tab = new TabItem
            {
                Header = $"Workspace {tabIndex}"
            };

            var browserTab = new BrowserTab();
            tab.Content = browserTab;

            BrowserTabs.Items.Add(tab);
            BrowserTabs.SelectedItem = tab;

            // Initialize the browser tab
            _ = browserTab.Initialize(_selectedAdapter, _currentPublicIp);
        }

        private void AddTab_Click(object sender, RoutedEventArgs e)
        {
            AddNewTab();
        }

        private void CloseTab_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.TemplatedParent is TabItem tabItem)
            {
                BrowserTabs.Items.Remove(tabItem);

                // If no tabs left, close app or add new one? 
                // Usually browsers close if last tab is closed.
                if (BrowserTabs.Items.Count == 0)
                {
                    Close();
                }
            }
        }

        private void BrowserTabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Handle selection changes if needed
        }

        private void UpdateWorkspaceContext()
        {
            if (_selectedAdapter == null)
            {
                AdapterNameText.Text = "None selected";
                PublicIpChipText.Text = "—";
                return;
            }

            var adapterLabel = string.IsNullOrWhiteSpace(_selectedAdapter.DisplayName)
                ? (_selectedAdapter.Description ?? _selectedAdapter.Name)
                : _selectedAdapter.DisplayName;

            AdapterNameText.Text = adapterLabel;
            PublicIpChipText.Text = _currentPublicIp;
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
                Close();
            }
            else if (_selectedAdapter == null)
            {
                UpdateWorkspaceContext();
            }
        }

        private void SettingsButton_Click(object sender, RoutedEventArgs e)
        {
            ShowAdapterSelection();
        }

        protected override void OnClosed(EventArgs e)
        {
            _bindingEngine?.Dispose();
            base.OnClosed(e);
        }
    }
}
