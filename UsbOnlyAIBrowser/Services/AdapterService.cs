using System;
using System.Collections.Generic;
using System.Linq;
using System.Management;
using System.Net;
using System.Net.NetworkInformation;
using UsbOnlyAIBrowser.Models;

namespace UsbOnlyAIBrowser.Services
{
    public static class AdapterService
    {
        public static List<NetworkAdapterInfo> GetAllAdapters()
        {
            var result = new List<NetworkAdapterInfo>();

            var wmiByIndex = new Dictionary<int, (string Name, string? PnpId, bool Physical)>();
            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT Name, InterfaceIndex, PNPDeviceID, PhysicalAdapter FROM Win32_NetworkAdapter");
                foreach (ManagementObject mo in searcher.Get())
                {
                    int index = mo["InterfaceIndex"] is int i ? i : -1;
                    if (index < 0) continue;
                    string name = mo["Name"]?.ToString() ?? string.Empty;
                    string? pnp = mo["PNPDeviceID"]?.ToString();
                    bool physical = mo["PhysicalAdapter"] is bool b && b;
                    wmiByIndex[index] = (name, pnp, physical);
                }
            }
            catch { }

            foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                try
                {
                    var props = ni.GetIPProperties();
                    var ipv4Props = props.GetIPv4Properties();
                    if (ipv4Props == null) continue;
                    var index = ipv4Props.Index;

                    var unicast = props.UnicastAddresses.FirstOrDefault(u => u.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork);
                    var gateway = props.GatewayAddresses.FirstOrDefault(g => g.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork);
                    if (unicast == null) continue;

                    string mac = ni.GetPhysicalAddress()?.ToString() ?? string.Empty;
                    string desc = ni.Description ?? ni.Name;

                    wmiByIndex.TryGetValue(index, out var wmi);
                    string? pnpId = wmi.PnpId;
                    bool isUsb = (pnpId ?? string.Empty).ToUpperInvariant().Contains("USB");
                    bool isWireless = ni.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 || desc.Contains("Wireless", StringComparison.OrdinalIgnoreCase) || desc.Contains("Wi-Fi", StringComparison.OrdinalIgnoreCase);

                    var info = new NetworkAdapterInfo
                    {
                        Name = ni.Name,
                        Description = desc,
                        InterfaceIndex = index,
                        IPv4Address = unicast?.Address,
                        Gateway = gateway?.Address,
                        MacAddress = mac,
                        PnpDeviceId = pnpId,
                        IsUsbWifi = isUsb && isWireless,
                        IsInternalWifi = !isUsb && isWireless,
                        DnsServers = props.DnsAddresses.Where(a => a.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork).ToList()
                    };

                    // Only include adapters that have IPv4 assigned
                    if (info.IPv4Address != null)
                    {
                        result.Add(info);
                    }
                }
                catch { }
            }

            // Prefer USB Wi-Fi first in ordering
            return result
                .OrderByDescending(a => a.IsUsbWifi)
                .ThenByDescending(a => a.HasUsableGateway)
                .ThenBy(a => a.Name)
                .ToList();
        }
    }
}
