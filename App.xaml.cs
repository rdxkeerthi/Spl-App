using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Web.WebView2.Core;
using AIBrowser.Services;

namespace AIBrowser
{
    public partial class App : Application
    {
        private static CoreWebView2Environment? _sharedWebView2Environment;
        private static readonly object _environmentLock = new object();
        private static bool _isInitializingEnvironment = false;

        /// <summary>
        /// Gets the shared WebView2 environment for the entire application
        /// </summary>
        public static async Task<CoreWebView2Environment> GetSharedWebView2EnvironmentAsync()
        {
            // Return existing environment if already created
            if (_sharedWebView2Environment != null)
            {
                return _sharedWebView2Environment;
            }

            // Prevent multiple simultaneous initializations
            lock (_environmentLock)
            {
                if (_isInitializingEnvironment)
                {
                    // Wait for initialization to complete
                    while (_isInitializingEnvironment)
                    {
                        System.Threading.Thread.Sleep(100);
                    }
                    return _sharedWebView2Environment!;
                }

                _isInitializingEnvironment = true;
            }

            try
            {
                // Create user data folder in AppData
                var userDataFolder = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "AIBrowser",
                    "WebView2Data"
                );

                Directory.CreateDirectory(userDataFolder);

                // Create environment with custom options
                _sharedWebView2Environment = await CoreWebView2Environment.CreateAsync(
                    null,
                    userDataFolder,
                    new CoreWebView2EnvironmentOptions
                    {
                        AdditionalBrowserArguments = "--disable-web-security --disable-features=IsolateOrigins,site-per-process --enable-features=msWebView2EnableDraggableRegions"
                    });

                return _sharedWebView2Environment;
            }
            finally
            {
                lock (_environmentLock)
                {
                    _isInitializingEnvironment = false;
                }
            }
        }

        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            try
            {
                // Check and install WebView2 runtime if needed
                var runtimeAvailable = await WebView2RuntimeManager.EnsureRuntimeAvailableAsync();

                if (!runtimeAvailable)
                {
                    MessageBox.Show(
                        "WebView2 Runtime is required to run this application.\n" +
                        "The application will now exit.",
                        "Missing Requirement",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                    Shutdown();
                    return;
                }

                // Pre-initialize WebView2 environment
                await GetSharedWebView2EnvironmentAsync();

                // Set up global exception handling
                DispatcherUnhandledException += (sender, args) =>
                {
                    var errorMessage = $"An unexpected error occurred:\n\n{args.Exception.Message}";

                    // Log the error (in production, send to logging service)
                    System.Diagnostics.Debug.WriteLine($"Unhandled exception: {args.Exception}");

                    MessageBox.Show(
                        errorMessage,
                        "Error",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);

                    args.Handled = true;
                };

                AppDomain.CurrentDomain.UnhandledException += (sender, args) =>
                {
                    var exception = args.ExceptionObject as Exception;
                    var errorMessage = exception != null
                        ? $"A critical error occurred:\n\n{exception.Message}"
                        : "A critical error occurred.";

                    MessageBox.Show(
                        errorMessage,
                        "Critical Error",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                };
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Failed to start application:\n\n{ex.Message}",
                    "Startup Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                Shutdown();
            }
        }

        protected override void OnExit(ExitEventArgs e)
        {
            // Cleanup WebView2 environment reference
            _sharedWebView2Environment = null;

            base.OnExit(e);
        }
    }
}
