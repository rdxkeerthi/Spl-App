using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;

namespace UsbOnlyAIBrowser.Models
{
    public class NetworkAdapterInfo
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int InterfaceIndex { get; set; }
        public IPAddress? IPv4Address { get; set; }
        public IPAddress? Gateway { get; set; }
        public string MacAddress { get; set; } = string.Empty;
        public string? PnpDeviceId { get; set; }
        public bool IsUsbWifi { get; set; }
        public bool IsInternalWifi { get; set; }
        public List<IPAddress> DnsServers { get; set; } = new();

        public string DisplayLabel
        {
            get
            {
                var tags = new List<string>();
                if (IsUsbWifi) tags.Add("USB Wi-Fi");
                if (IsInternalWifi) tags.Add("Internal Wi-Fi");
                var tagStr = tags.Count > 0 ? $" [{string.Join(", ", tags)}]" : string.Empty;
                var ip = IPv4Address?.ToString() ?? "No IPv4";
                return $"{Name}{tagStr} — {ip}";
            }
        }

        public bool HasUsableGateway => IPv4Address != null && Gateway != null;
    }
}
