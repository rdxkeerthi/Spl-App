using System;
using System.IO;
using System.Text.Json;
using UsbOnlyAIBrowser.Models;
using System.Net;

namespace UsbOnlyAIBrowser.Services
{
    public class AppSettings
    {
        public int SelectedInterfaceIndex { get; set; }
        public string? SelectedAdapterName { get; set; }
        public string? SelectedIPv4 { get; set; }
        public int ProxyPort { get; set; } = 8899;
    }

    public static class SettingsService
    {
        private static readonly string Root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "UsbOnlyAIBrowser");
        private static readonly string FilePath = Path.Combine(Root, "settings.json");

        public static AppSettings Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    var json = File.ReadAllText(FilePath);
                    var s = JsonSerializer.Deserialize<AppSettings>(json);
                    if (s != null) return s;
                }
            }
            catch { }
            return new AppSettings();
        }

        public static void Save(AppSettings settings)
        {
            try
            {
                Directory.CreateDirectory(Root);
                var json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(FilePath, json);
            }
            catch { }
        }
    }
}
