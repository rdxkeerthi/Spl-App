using System;
using System.Collections.Generic;
using System.Linq;

namespace UsbOnlyAIBrowser.Services
{
    public static class AllowedHosts
    {
        private static readonly string[] Domains = new[]
        {
            "chat.openai.com",
            "chatgpt.com",
            "gemini.google.com",
            "claude.ai",
            "sonnet.ai"
        };

        public static bool IsAllowed(string? host)
        {
            if (string.IsNullOrWhiteSpace(host)) return false;
            host = host.ToLowerInvariant();
            foreach (var d in Domains)
            {
                if (host == d) return true;
                if (host.EndsWith("." + d)) return true;
            }
            return false;
        }

        public static IReadOnlyList<string> List => Domains;
    }
}
