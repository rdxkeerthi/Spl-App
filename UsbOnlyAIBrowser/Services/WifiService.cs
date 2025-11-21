using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using UsbOnlyAIBrowser.Models;

namespace UsbOnlyAIBrowser.Services
{
    public static class WifiService
    {
        public static async Task<List<WiFiNetwork>> ScanAsync(string interfaceName, CancellationToken ct = default)
        {
            var result = new List<WiFiNetwork>();
            var args = $"wlan show networks mode=Bssid interface=\"{interfaceName}\"";
            var text = await RunNetshAsync(args, ct);
            if (string.IsNullOrWhiteSpace(text)) return result;

            // Parse netsh output (English). Example tokens: "SSID 1 : MyWifi", "Signal             : 84%", "Authentication    : WPA2-Personal", "Encryption        : CCMP"
            // We'll scan line by line.
            string? currentSsid = null;
            int currentSignal = 0;
            string auth = "";
            string enc = "";
            foreach (var rawLine in text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var line = rawLine.Trim();
                if (line.StartsWith("SSID ", StringComparison.OrdinalIgnoreCase))
                {
                    if (currentSsid != null)
                    {
                        result.Add(new WiFiNetwork { SSID = currentSsid, Signal = currentSignal, Authentication = auth, Encryption = enc, IsSecure = !string.IsNullOrEmpty(auth) && !auth.Contains("Open", StringComparison.OrdinalIgnoreCase) });
                    }
                    var idx = line.IndexOf(':');
                    currentSsid = idx >= 0 ? line[(idx + 1)..].Trim() : line.Trim();
                    currentSignal = 0; auth = enc = string.Empty;
                }
                else if (line.StartsWith("Signal", StringComparison.OrdinalIgnoreCase))
                {
                    var m = Regex.Match(line, @"(\d+)%");
                    if (m.Success) int.TryParse(m.Groups[1].Value, out currentSignal);
                }
                else if (line.StartsWith("Authentication", StringComparison.OrdinalIgnoreCase))
                {
                    var idx = line.IndexOf(':');
                    auth = idx >= 0 ? line[(idx + 1)..].Trim() : line;
                }
                else if (line.StartsWith("Encryption", StringComparison.OrdinalIgnoreCase))
                {
                    var idx = line.IndexOf(':');
                    enc = idx >= 0 ? line[(idx + 1)..].Trim() : line;
                }
            }
            if (currentSsid != null)
            {
                result.Add(new WiFiNetwork { SSID = currentSsid, Signal = currentSignal, Authentication = auth, Encryption = enc, IsSecure = !string.IsNullOrEmpty(auth) && !auth.Contains("Open", StringComparison.OrdinalIgnoreCase) });
            }
            // De-duplicate by SSID keeping strongest
            return result
                .GroupBy(n => n.SSID)
                .Select(g => g.OrderByDescending(x => x.Signal).First())
                .OrderByDescending(x => x.Signal)
                .ToList();
        }

        public static async Task<bool> ConnectAsync(string interfaceName, string ssid, string? password, CancellationToken ct = default)
        {
            // If open network
            if (string.IsNullOrWhiteSpace(password))
            {
                // Try simple connect (will auto create profile for open)
                var out1 = await RunNetshAsync($"wlan connect name=\"{ssid}\" ssid=\"{ssid}\" interface=\"{interfaceName}\"", ct);
                if (!string.IsNullOrEmpty(out1) && out1.IndexOf("completed successfully", StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
                // Create open profile XML
                var xml = BuildProfileXmlOpen(ssid);
                return await ApplyProfileAndConnectAsync(interfaceName, ssid, xml, ct);
            }
            else
            {
                // WPA2-Personal profile
                var xml = BuildProfileXmlWpa2Psk(ssid, password);
                var ok = await ApplyProfileAndConnectAsync(interfaceName, ssid, xml, ct);
                if (!ok)
                {
                    // Try WPA3 SAE
                    var xml3 = BuildProfileXmlWpa3Sae(ssid, password);
                    ok = await ApplyProfileAndConnectAsync(interfaceName, ssid, xml3, ct);
                }
                return ok;
            }
        }

        private static async Task<bool> ApplyProfileAndConnectAsync(string iface, string ssid, string profileXml, CancellationToken ct)
        {
            var tmp = Path.GetTempFileName();
            await File.WriteAllTextAsync(tmp, profileXml, Encoding.UTF8, ct);
            try
            {
                var add = await RunNetshAsync($"wlan add profile filename=\"{tmp}\" interface=\"{iface}\" user=current", ct);
                var okAdd = !string.IsNullOrEmpty(add) && (add.Contains("added on interface", StringComparison.OrdinalIgnoreCase) || add.Contains("updated on interface", StringComparison.OrdinalIgnoreCase));
                var conn = await RunNetshAsync($"wlan connect name=\"{ssid}\" ssid=\"{ssid}\" interface=\"{iface}\"", ct);
                var okConn = !string.IsNullOrEmpty(conn) && conn.IndexOf("completed successfully", StringComparison.OrdinalIgnoreCase) >= 0;
                return okAdd && okConn;
            }
            finally
            {
                try { File.Delete(tmp); } catch { }
            }
        }

        private static string BuildProfileXmlOpen(string ssid) => $@"<?xml version=""1.0""?>
<WLANProfile xmlns=""http://www.microsoft.com/networking/WLAN/profile/v1"">
    <name>{EscapeXml(ssid)}</name>
    <SSIDConfig>
        <SSID>
            <name>{EscapeXml(ssid)}</name>
        </SSID>
    </SSIDConfig>
    <connectionType>ESS</connectionType>
    <connectionMode>auto</connectionMode>
    <MSM>
        <security>
            <authEncryption>
                <authentication>open</authentication>
                <encryption>none</encryption>
                <useOneX>false</useOneX>
            </authEncryption>
        </security>
    </MSM>
</WLANProfile>";

        private static string BuildProfileXmlWpa2Psk(string ssid, string key) => $@"<?xml version=""1.0""?>
<WLANProfile xmlns=""http://www.microsoft.com/networking/WLAN/profile/v1"">
    <name>{EscapeXml(ssid)}</name>
    <SSIDConfig>
        <SSID>
            <name>{EscapeXml(ssid)}</name>
        </SSID>
    </SSIDConfig>
    <connectionType>ESS</connectionType>
    <connectionMode>auto</connectionMode>
    <MSM>
        <security>
            <authEncryption>
                <authentication>WPA2PSK</authentication>
                <encryption>AES</encryption>
                <useOneX>false</useOneX>
            </authEncryption>
            <sharedKey>
                <keyType>passPhrase</keyType>
                <protected>false</protected>
                <keyMaterial>{EscapeXml(key)}</keyMaterial>
            </sharedKey>
        </security>
    </MSM>
</WLANProfile>";

        private static string BuildProfileXmlWpa3Sae(string ssid, string key) => $@"<?xml version=""1.0""?>
<WLANProfile xmlns=""http://www.microsoft.com/networking/WLAN/profile/v1"">
    <name>{EscapeXml(ssid)}</name>
    <SSIDConfig>
        <SSID>
            <name>{EscapeXml(ssid)}</name>
        </SSID>
    </SSIDConfig>
    <connectionType>ESS</connectionType>
    <connectionMode>auto</connectionMode>
    <MSM>
        <security>
            <authEncryption>
                <authentication>WPA3SAE</authentication>
                <encryption>GCMP256</encryption>
                <useOneX>false</useOneX>
            </authEncryption>
            <sharedKey>
                <keyType>passPhrase</keyType>
                <protected>false</protected>
                <keyMaterial>{EscapeXml(key)}</keyMaterial>
            </sharedKey>
        </security>
    </MSM>
</WLANProfile>";

        private static string EscapeXml(string s) => System.Security.SecurityElement.Escape(s) ?? string.Empty;

        private static async Task<string> RunNetshAsync(string arguments, CancellationToken ct)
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
            await p.WaitForExitAsync(ct);
            return sb.ToString();
        }
    }
}
