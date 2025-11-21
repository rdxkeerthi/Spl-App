using System;
using System.Collections.Generic;
using System.Linq;
using System.Management;
using System.Net.NetworkInformation;
using AIBrowser.Models;

namespace AIBrowser.Services
{
    /// <summary>
    /// Manages network adapter enumeration and USB detection
    /// </summary>
    public class AdapterManager
    {
        /// <summary>
        /// Enumerate all network adapters with detailed information
        /// </summary>
        public List<NetworkAdapter> EnumerateAdapters()
        {
            var adapters = new List<NetworkAdapter>();

            try
            {
                // Get network interfaces
                var interfaces = NetworkInterface.GetAllNetworkInterfaces();

                // Get WMI adapter information for USB detection
                var wmiAdapters = GetWmiAdapterInfo();

                foreach (var iface in interfaces)
                {
                    // Skip loopback and tunnel adapters
                    if (iface.NetworkInterfaceType == NetworkInterfaceType.Loopback ||
                        iface.NetworkInterfaceType == NetworkInterfaceType.Tunnel)
                        continue;

                    var ipProps = iface.GetIPProperties();
                    var ipv4 = ipProps.UnicastAddresses
                        .FirstOrDefault(addr => addr.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork);

                    if (ipv4 == null)
                        continue; // Skip adapters without IPv4

                    var gateway = ipProps.GatewayAddresses.FirstOrDefault()?.Address.ToString() ?? "";

                    // Get WMI info for this adapter
                    var wmiInfo = wmiAdapters.FirstOrDefault(w => 
                        w.Name.Equals(iface.Name, StringComparison.OrdinalIgnoreCase) ||
                        w.Description.Equals(iface.Description, StringComparison.OrdinalIgnoreCase));

                    var adapter = new NetworkAdapter
                    {
                        Name = iface.Name,
                        Description = iface.Description,
                        InterfaceIndex = ipProps.GetIPv4Properties()?.Index ?? 0,
                        InterfaceGuid = Guid.TryParse(iface.Id, out var guid) ? guid : Guid.Empty,
                        IPv4Address = ipv4.Address.ToString(),
                        Gateway = gateway,
                        MacAddress = FormatMacAddress(iface.GetPhysicalAddress().ToString()),
                        PnpDeviceId = wmiInfo?.PnpDeviceId ?? "",
                        IsUsb = IsUsbAdapter(wmiInfo?.PnpDeviceId ?? ""),
                        IsWiFi = iface.NetworkInterfaceType == NetworkInterfaceType.Wireless80211,
                        IsActive = iface.OperationalStatus == OperationalStatus.Up,
                        Speed = iface.Speed,
                        Status = iface.OperationalStatus.ToString()
                    };

                    adapters.Add(adapter);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error enumerating adapters: {ex.Message}");
            }

            return adapters.OrderByDescending(a => a.IsUsb)
                          .ThenByDescending(a => a.IsActive)
                          .ToList();
        }

        /// <summary>
        /// Get WMI adapter information for USB detection
        /// </summary>
        private List<WmiAdapterInfo> GetWmiAdapterInfo()
        {
            var adapters = new List<WmiAdapterInfo>();

            try
            {
                using var searcher = new ManagementObjectSearcher(
                    "SELECT * FROM Win32_NetworkAdapter WHERE NetEnabled = TRUE");

                foreach (ManagementObject obj in searcher.Get())
                {
                    adapters.Add(new WmiAdapterInfo
                    {
                        Name = obj["Name"]?.ToString() ?? "",
                        Description = obj["Description"]?.ToString() ?? "",
                        PnpDeviceId = obj["PNPDeviceID"]?.ToString() ?? ""
                    });
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error querying WMI: {ex.Message}");
            }

            return adapters;
        }

        /// <summary>
        /// Check if adapter is USB based on PNP Device ID
        /// </summary>
        private bool IsUsbAdapter(string pnpDeviceId)
        {
            if (string.IsNullOrWhiteSpace(pnpDeviceId))
                return false;

            return pnpDeviceId.Contains("USB", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Format MAC address with colons
        /// </summary>
        private string FormatMacAddress(string mac)
        {
            if (string.IsNullOrWhiteSpace(mac))
                return "";

            // Insert colons every 2 characters
            return string.Join(":", Enumerable.Range(0, mac.Length / 2)
                .Select(i => mac.Substring(i * 2, 2)));
        }

        private class WmiAdapterInfo
        {
            public string Name { get; set; } = "";
            public string Description { get; set; } = "";
            public string PnpDeviceId { get; set; } = "";
        }
    }
}
