using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace AIBrowser.Models
{
    /// <summary>
    /// Represents a Wi-Fi network
    /// </summary>
    public class WiFiNetwork
    {
        public string SSID { get; set; } = string.Empty;
        public int SignalQuality { get; set; } // 0-100
        public string SecurityType { get; set; } = string.Empty;
        public bool IsConnected { get; set; }
        public string InterfaceName { get; set; } = string.Empty;
        public Guid InterfaceGuid { get; set; }

        public string SignalStrength
        {
            get
            {
                if (SignalQuality >= 80) return "Excellent";
                if (SignalQuality >= 60) return "Good";
                if (SignalQuality >= 40) return "Fair";
                if (SignalQuality >= 20) return "Weak";
                return "Very Weak";
            }
        }

        public string SignalIcon
        {
            get
            {
                if (SignalQuality >= 80) return "📶";
                if (SignalQuality >= 60) return "📶";
                if (SignalQuality >= 40) return "📶";
                if (SignalQuality >= 20) return "📶";
                return "📶";
            }
        }

        public string SecurityIcon
        {
            get
            {
                return SecurityType.Contains("Open") ? "🔓" : "🔒";
            }
        }

        public bool RequiresPassword
        {
            get
            {
                return !SecurityType.Contains("Open");
            }
        }
    }
}
