using System;
using System.Collections.Generic;

namespace AIBrowser.Models
{
    /// <summary>
    /// Application configuration and settings
    /// </summary>
    public class AppSettings
    {
        public string? SelectedAdapterName { get; set; }
        public int? SelectedAdapterIndex { get; set; }
        public string? SelectedAdapterIPv4 { get; set; }
        public DateTime LastUpdated { get; set; } = DateTime.Now;

        /// <summary>
        /// Allowed AI chat websites
        /// </summary>
        public static readonly HashSet<string> AllowedDomains = new(StringComparer.OrdinalIgnoreCase)
        {
            "chat.openai.com",
            "chatgpt.com",
            "gemini.google.com",
            "claude.ai",
            "sonnet.ai",
            "api.ipify.org"  // For public IP detection
        };

        /// <summary>
        /// Check if a URL is allowed
        /// </summary>
        public static bool IsUrlAllowed(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
                return false;

            try
            {
                var uri = new Uri(url);
                return AllowedDomains.Contains(uri.Host);
            }
            catch
            {
                return false;
            }
        }
    }
}
