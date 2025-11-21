using System;
using System.IO;
using System.Text.Json;
using AIBrowser.Models;

namespace AIBrowser.Services
{
    /// <summary>
    /// Manages application settings persistence
    /// </summary>
    public class ConfigManager
    {
        private static readonly string ConfigDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "AIBrowser");

        private static readonly string ConfigFile = Path.Combine(ConfigDirectory, "settings.json");

        /// <summary>
        /// Load settings from file
        /// </summary>
        public AppSettings LoadSettings()
        {
            try
            {
                if (!File.Exists(ConfigFile))
                {
                    return new AppSettings();
                }

                var json = File.ReadAllText(ConfigFile);
                return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading settings: {ex.Message}");
                return new AppSettings();
            }
        }

        /// <summary>
        /// Save settings to file
        /// </summary>
        public void SaveSettings(AppSettings settings)
        {
            try
            {
                // Ensure directory exists
                Directory.CreateDirectory(ConfigDirectory);

                settings.LastUpdated = DateTime.Now;

                var options = new JsonSerializerOptions
                {
                    WriteIndented = true
                };

                var json = JsonSerializer.Serialize(settings, options);
                File.WriteAllText(ConfigFile, json);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error saving settings: {ex.Message}");
            }
        }

        /// <summary>
        /// Save selected adapter
        /// </summary>
        public void SaveSelectedAdapter(NetworkAdapter adapter)
        {
            var settings = LoadSettings();
            settings.SelectedAdapterName = adapter.Name;
            settings.SelectedAdapterIndex = adapter.InterfaceIndex;
            settings.SelectedAdapterIPv4 = adapter.IPv4Address;
            SaveSettings(settings);
        }

        /// <summary>
        /// Get last selected adapter name
        /// </summary>
        public string? GetLastSelectedAdapterName()
        {
            var settings = LoadSettings();
            return settings.SelectedAdapterName;
        }
    }
}
