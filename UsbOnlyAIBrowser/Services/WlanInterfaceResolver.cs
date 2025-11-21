using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace UsbOnlyAIBrowser.Services
{
    public class WlanInterfaceInfo
    {
        public string Name { get; set; } = string.Empty;
        public string PhysicalAddress { get; set; } = string.Empty; // as reported by netsh, e.g., 11:22:33:AA:BB:CC or 11-22-...
        public string State { get; set; } = string.Empty;
    }

    public static class WlanInterfaceResolver
    {
        public static async Task<List<WlanInterfaceInfo>> GetInterfacesAsync()
        {
            var text = await RunNetshAsync("wlan show interfaces");
            var list = new List<WlanInterfaceInfo>();
            if (string.IsNullOrWhiteSpace(text)) return list;
            WlanInterfaceInfo? cur = null;
            foreach (var raw in text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var line = raw.Trim();
                if (line.StartsWith("Name", StringComparison.OrdinalIgnoreCase))
                {
                    cur = new WlanInterfaceInfo();
                    list.Add(cur);
                    cur.Name = AfterColon(line);
                }
                else if (cur != null)
                {
                    if (line.StartsWith("Physical address", StringComparison.OrdinalIgnoreCase))
                        cur.PhysicalAddress = NormalizeMac(AfterColon(line));
                    else if (line.StartsWith("State", StringComparison.OrdinalIgnoreCase))
                        cur.State = AfterColon(line);
                }
            }
            return list;
        }

        public static async Task<string?> ResolveInterfaceNameByMacAsync(string macNoSep)
        {
            var normalized = NormalizeMac(macNoSep);
            var list = await GetInterfacesAsync();
            var match = list.FirstOrDefault(i => NormalizeMac(i.PhysicalAddress) == normalized);
            return match?.Name;
        }

        private static string AfterColon(string s)
        {
            var idx = s.IndexOf(':');
            return idx >= 0 ? s[(idx + 1)..].Trim() : s.Trim();
        }

        private static string NormalizeMac(string mac)
        {
            var filtered = new string(mac.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
            return filtered;
        }

        private static async Task<string> RunNetshAsync(string arguments)
        {
            var psi = new ProcessStartInfo("netsh", arguments)
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
            };
            using var p = Process.Start(psi)!;
            var sb = new StringBuilder();
            p.OutputDataReceived += (s, e) => { if (e.Data != null) sb.AppendLine(e.Data); };
            p.ErrorDataReceived += (s, e) => { if (e.Data != null) sb.AppendLine(e.Data); };
            p.BeginOutputReadLine();
            p.BeginErrorReadLine();
            await p.WaitForExitAsync();
            return sb.ToString();
        }
    }
}
