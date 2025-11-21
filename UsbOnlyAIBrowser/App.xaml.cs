using System.Configuration;
using System.Data;
using System.Windows;
using System;
using System.Threading.Tasks;
using UsbOnlyAIBrowser.Services;

namespace UsbOnlyAIBrowser;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        this.DispatcherUnhandledException += (s, ex) =>
        {
            Logging.Error("Dispatcher exception", ex.Exception);
            MessageBox.Show(ex.Exception.Message, "Application Error");
            ex.Handled = true;
        };
        AppDomain.CurrentDomain.UnhandledException += (s, ex) =>
        {
            Logging.Error("Unhandled exception", ex.ExceptionObject as Exception);
            MessageBox.Show("A fatal error occurred. See log for details.", "Application Error");
        };
        TaskScheduler.UnobservedTaskException += (s, ex) =>
        {
            Logging.Error("Unobserved task exception", ex.Exception);
            ex.SetObserved();
        };
    }
}

