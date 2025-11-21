using System;

namespace UsbOnlyAIBrowser.Models
{
    public class WiFiNetwork
    {
        public string SSID { get; set; } = string.Empty;
        public int Signal { get; set; } // 0-100
        public bool IsSecure { get; set; }
        public string Authentication { get; set; } = string.Empty;
        public string Encryption { get; set; } = string.Empty;
        public override string ToString() => $"{SSID} {(IsSecure ? "(Secure)" : "(Open)")} — {Signal}%";
    }
}
