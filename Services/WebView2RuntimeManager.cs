using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Web.WebView2.Core;

namespace AIBrowser.Services
{
    /// <summary>
    /// Manages WebView2 runtime installation and availability
    /// </summary>
    public class WebView2RuntimeManager
    {
        private const string BOOTSTRAPPER_URL = "https://go.microsoft.com/fwlink/p/?LinkId=2124703";
        private const string BOOTSTRAPPER_FILENAME = "MicrosoftEdgeWebview2Setup.exe";

        /// <summary>
        /// Checks if WebView2 runtime is available on the system
        /// </summary>
        public static bool IsRuntimeAvailable()
        {
            try
            {
                var version = CoreWebView2Environment.GetAvailableBrowserVersionString();
                return !string.IsNullOrEmpty(version);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Gets the installed WebView2 runtime version
        /// </summary>
        public static string? GetInstalledVersion()
        {
            try
            {
                return CoreWebView2Environment.GetAvailableBrowserVersionString();
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Downloads and installs the WebView2 runtime
        /// </summary>
        public static async Task<bool> InstallRuntimeAsync(IProgress<string>? progress = null)
        {
            try
            {
                progress?.Report("Downloading WebView2 runtime installer...");

                // Download bootstrapper
                var bootstrapperPath = Path.Combine(Path.GetTempPath(), BOOTSTRAPPER_FILENAME);
                
                using (var httpClient = new HttpClient())
                {
                    httpClient.Timeout = TimeSpan.FromMinutes(5);
                    var response = await httpClient.GetAsync(BOOTSTRAPPER_URL);
                    response.EnsureSuccessStatusCode();

                    await using var fileStream = File.Create(bootstrapperPath);
                    await response.Content.CopyToAsync(fileStream);
                }

                progress?.Report("Installing WebView2 runtime...");

                // Run installer
                var startInfo = new ProcessStartInfo
                {
                    FileName = bootstrapperPath,
                    Arguments = "/silent /install",
                    UseShellExecute = true,
                    Verb = "runas" // Request admin privileges
                };

                using var process = Process.Start(startInfo);
                if (process == null)
                {
                    progress?.Report("Failed to start installer.");
                    return false;
                }

                await process.WaitForExitAsync();

                // Clean up
                try
                {
                    File.Delete(bootstrapperPath);
                }
                catch
                {
                    // Ignore cleanup errors
                }

                if (process.ExitCode == 0)
                {
                    progress?.Report("WebView2 runtime installed successfully!");
                    return true;
                }
                else
                {
                    progress?.Report($"Installation failed with exit code: {process.ExitCode}");
                    return false;
                }
            }
            catch (Exception ex)
            {
                progress?.Report($"Installation error: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Shows a dialog to install WebView2 runtime if not available
        /// </summary>
        public static async Task<bool> EnsureRuntimeAvailableAsync()
        {
            if (IsRuntimeAvailable())
            {
                return true;
            }

            var result = MessageBox.Show(
                "This application requires Microsoft Edge WebView2 Runtime to function.\n\n" +
                "Would you like to download and install it now?\n\n" +
                "The installation is free and will take a few minutes.",
                "WebView2 Runtime Required",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
            {
                return false;
            }

            // Show progress window
            var progressWindow = new Window
            {
                Title = "Installing WebView2 Runtime",
                Width = 400,
                Height = 150,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                ResizeMode = ResizeMode.NoResize,
                WindowStyle = WindowStyle.ToolWindow
            };

            var textBlock = new System.Windows.Controls.TextBlock
            {
                Text = "Preparing installation...",
                Margin = new Thickness(20),
                TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center
            };

            progressWindow.Content = textBlock;
            progressWindow.Show();

            var progress = new Progress<string>(message =>
            {
                textBlock.Dispatcher.Invoke(() => textBlock.Text = message);
            });

            var success = await InstallRuntimeAsync(progress);

            progressWindow.Close();

            if (success)
            {
                MessageBox.Show(
                    "WebView2 Runtime has been installed successfully!\n\n" +
                    "The application will now start.",
                    "Installation Complete",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return true;
            }
            else
            {
                MessageBox.Show(
                    "Failed to install WebView2 Runtime.\n\n" +
                    "Please download and install it manually from:\n" +
                    "https://developer.microsoft.com/microsoft-edge/webview2/",
                    "Installation Failed",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return false;
            }
        }
    }
}
