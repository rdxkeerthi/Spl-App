using System;
using System.Windows;
using System.Windows.Input;

namespace SafeExamBrowser.Client.UI
{
    /// <summary>
    /// Example integration of AIBrowser into SEB MainWindow
    /// Add this code to your SEB MainWindow.xaml.cs
    /// </summary>
    public partial class MainWindow : Window
    {
        // ... existing SEB code ...

        /// <summary>
        /// Override OnPreviewKeyDown to add Ctrl+P keybinding for AI Browser
        /// </summary>
        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            base.OnPreviewKeyDown(e);
            
            // Ctrl+P to toggle AI Browser
            if (e.Key == Key.P && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
            {
                HandleAIBrowserToggle();
                e.Handled = true;
                return;
            }
        }

        /// <summary>
        /// Handle AI Browser toggle (Ctrl+P)
        /// </summary>
        private void HandleAIBrowserToggle()
        {
            try
            {
                // Check if USB dongle is available
                if (!AIBrowser.PublicEntry.IsUSBDongleAvailable())
                {
                    ShowDongleNotFoundError();
                    return;
                }

                // Get adapter info for logging
                var adapterInfo = AIBrowser.PublicEntry.GetCurrentAdapter();
                if (adapterInfo != null)
                {
                    LogInfo($"AI Browser: Using adapter {adapterInfo.Description} ({adapterInfo.IPv4Address})");
                }

                // Toggle AI Browser
                AIBrowser.PublicEntry.ToggleBrowser();

                // Enable clipboard when AI Browser is open
                if (AIBrowser.PublicEntry.IsBrowserOpen())
                {
                    AIBrowser.PublicEntry.SetClipboardEnabled(true);
                    LogInfo("AI Browser: Opened - Clipboard enabled");
                }
                else
                {
                    AIBrowser.PublicEntry.SetClipboardEnabled(false);
                    LogInfo("AI Browser: Closed - Clipboard disabled");
                }
            }
            catch (Exception ex)
            {
                ShowAIBrowserError(ex);
            }
        }

        /// <summary>
        /// Show error when USB dongle is not found
        /// </summary>
        private void ShowDongleNotFoundError()
        {
            MessageBox.Show(
                "USB Wi-Fi dongle not detected.\n\n" +
                "Please ensure:\n" +
                "1. Dongle is plugged into USB port\n" +
                "2. Dongle has obtained an IP address\n" +
                "3. Dongle is enabled in Network Connections\n\n" +
                "Then try again.",
                "AI Browser - Dongle Not Found",
                MessageBoxButton.OK,
                MessageBoxImage.Warning
            );

            LogWarning("AI Browser: USB dongle not detected");
        }

        /// <summary>
        /// Show error when AI Browser fails to open
        /// </summary>
        private void ShowAIBrowserError(Exception ex)
        {
            MessageBox.Show(
                $"Failed to open AI Browser:\n\n{ex.Message}",
                "AI Browser Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error
            );

            LogError($"AI Browser error: {ex.Message}");
        }

        /// <summary>
        /// Log info message (replace with your SEB logging)
        /// </summary>
        private void LogInfo(string message)
        {
            // Replace with SEB's logging mechanism
            Console.WriteLine($"[INFO] {message}");
        }

        /// <summary>
        /// Log warning message (replace with your SEB logging)
        /// </summary>
        private void LogWarning(string message)
        {
            // Replace with SEB's logging mechanism
            Console.WriteLine($"[WARNING] {message}");
        }

        /// <summary>
        /// Log error message (replace with your SEB logging)
        /// </summary>
        private void LogError(string message)
        {
            // Replace with SEB's logging mechanism
            Console.WriteLine($"[ERROR] {message}");
        }

        /// <summary>
        /// Override OnClosing to ensure AI Browser is closed when SEB closes
        /// </summary>
        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            try
            {
                // Close AI Browser if open
                if (AIBrowser.PublicEntry.IsBrowserOpen())
                {
                    AIBrowser.PublicEntry.CloseBrowser();
                    LogInfo("AI Browser: Closed on SEB shutdown");
                }
            }
            catch (Exception ex)
            {
                LogError($"Error closing AI Browser: {ex.Message}");
            }

            base.OnClosing(e);
        }
    }
}
