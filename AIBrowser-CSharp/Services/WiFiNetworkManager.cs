using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using AIBrowser.Models;

namespace AIBrowser.Services
{
    /// <summary>
    /// Manages Wi-Fi network scanning and connections using Windows Native WiFi API
    /// </summary>
    public class WiFiNetworkManager : IDisposable
    {
        private IntPtr _clientHandle = IntPtr.Zero;
        private bool _disposed = false;

        public WiFiNetworkManager()
        {
            Initialize();
        }

        private void Initialize()
        {
            uint negotiatedVersion;
            var result = WlanOpenHandle(2, IntPtr.Zero, out negotiatedVersion, out _clientHandle);
            
            if (result != 0)
            {
                throw new Exception($"Failed to open WLAN handle. Error code: {result}");
            }
        }

        /// <summary>
        /// Scans for available Wi-Fi networks on the specified adapter
        /// </summary>
        public async Task<List<WiFiNetwork>> ScanNetworksAsync(Guid interfaceGuid)
        {
            return await Task.Run(() => ScanNetworks(interfaceGuid));
        }

        private List<WiFiNetwork> ScanNetworks(Guid interfaceGuid)
        {
            var networks = new List<WiFiNetwork>();

            try
            {
                // Trigger a scan
                WlanScan(_clientHandle, ref interfaceGuid, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
                
                // Wait for scan to complete
                System.Threading.Thread.Sleep(2000);

                // Get available networks
                IntPtr availableNetworkListPtr;
                var result = WlanGetAvailableNetworkList(
                    _clientHandle,
                    ref interfaceGuid,
                    0,
                    IntPtr.Zero,
                    out availableNetworkListPtr);

                if (result != 0)
                {
                    return networks;
                }

                try
                {
                    var networkList = Marshal.PtrToStructure<WLAN_AVAILABLE_NETWORK_LIST>(availableNetworkListPtr);
                    var networkPtr = new IntPtr(availableNetworkListPtr.ToInt64() + 8); // Skip dwNumberOfItems and dwIndex

                    for (int i = 0; i < networkList.dwNumberOfItems; i++)
                    {
                        var network = Marshal.PtrToStructure<WLAN_AVAILABLE_NETWORK>(networkPtr);
                        
                        var ssid = Encoding.ASCII.GetString(network.dot11Ssid.SSID, 0, (int)network.dot11Ssid.SSIDLength);
                        
                        // Skip hidden networks
                        if (!string.IsNullOrWhiteSpace(ssid))
                        {
                            networks.Add(new WiFiNetwork
                            {
                                SSID = ssid,
                                SignalQuality = (int)network.wlanSignalQuality,
                                SecurityType = GetSecurityType(network.dot11DefaultAuthAlgorithm, network.dot11DefaultCipherAlgorithm),
                                IsConnected = (network.dwFlags & 1) != 0,
                                InterfaceGuid = interfaceGuid
                            });
                        }

                        networkPtr = new IntPtr(networkPtr.ToInt64() + Marshal.SizeOf<WLAN_AVAILABLE_NETWORK>());
                    }
                }
                finally
                {
                    WlanFreeMemory(availableNetworkListPtr);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error scanning networks: {ex.Message}");
            }

            return networks.OrderByDescending(n => n.SignalQuality).ToList();
        }

        /// <summary>
        /// Connects to a Wi-Fi network
        /// </summary>
        public async Task<bool> ConnectToNetworkAsync(Guid interfaceGuid, string ssid, string password = "")
        {
            return await Task.Run(() => ConnectToNetwork(interfaceGuid, ssid, password));
        }

        private bool ConnectToNetwork(Guid interfaceGuid, string ssid, string password)
        {
            try
            {
                // Create connection profile XML
                var profileXml = CreateProfileXml(ssid, password);

                // Set profile
                var result = WlanSetProfile(
                    _clientHandle,
                    ref interfaceGuid,
                    0,
                    profileXml,
                    null,
                    true,
                    IntPtr.Zero,
                    out uint reasonCode);

                if (result != 0)
                {
                    return false;
                }

                // Connect to network
                var connectionParams = new WLAN_CONNECTION_PARAMETERS
                {
                    wlanConnectionMode = WLAN_CONNECTION_MODE.wlan_connection_mode_profile,
                    strProfile = ssid,
                    pDot11Ssid = IntPtr.Zero,
                    pDesiredBssidList = IntPtr.Zero,
                    dot11BssType = DOT11_BSS_TYPE.dot11_BSS_type_infrastructure,
                    dwFlags = 0
                };

                result = WlanConnect(_clientHandle, ref interfaceGuid, ref connectionParams, IntPtr.Zero);

                return result == 0;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error connecting to network: {ex.Message}");
                return false;
            }
        }

        private string CreateProfileXml(string ssid, string password)
        {
            if (string.IsNullOrEmpty(password))
            {
                // Open network
                return $@"<?xml version=""1.0""?>
<WLANProfile xmlns=""http://www.microsoft.com/networking/WLAN/profile/v1"">
    <name>{ssid}</name>
    <SSIDConfig>
        <SSID>
            <name>{ssid}</name>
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
            }
            else
            {
                // WPA2-PSK network
                return $@"<?xml version=""1.0""?>
<WLANProfile xmlns=""http://www.microsoft.com/networking/WLAN/profile/v1"">
    <name>{ssid}</name>
    <SSIDConfig>
        <SSID>
            <name>{ssid}</name>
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
                <keyMaterial>{password}</keyMaterial>
            </sharedKey>
        </security>
    </MSM>
</WLANProfile>";
            }
        }

        private string GetSecurityType(DOT11_AUTH_ALGORITHM auth, DOT11_CIPHER_ALGORITHM cipher)
        {
            if (auth == DOT11_AUTH_ALGORITHM.DOT11_AUTH_ALGO_80211_OPEN)
                return "Open";
            if (auth == DOT11_AUTH_ALGORITHM.DOT11_AUTH_ALGO_WPA2_PSK || auth == DOT11_AUTH_ALGORITHM.DOT11_AUTH_ALGO_WPA2)
                return "WPA2";
            if (auth == DOT11_AUTH_ALGORITHM.DOT11_AUTH_ALGO_WPA_PSK || auth == DOT11_AUTH_ALGORITHM.DOT11_AUTH_ALGO_WPA)
                return "WPA";
            if (auth == DOT11_AUTH_ALGORITHM.DOT11_AUTH_ALGO_WPA3_SAE)
                return "WPA3";
            
            return "Secured";
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                if (_clientHandle != IntPtr.Zero)
                {
                    WlanCloseHandle(_clientHandle, IntPtr.Zero);
                    _clientHandle = IntPtr.Zero;
                }
                _disposed = true;
            }
        }

        #region Native WiFi API Structures and Methods

        [DllImport("wlanapi.dll")]
        private static extern uint WlanOpenHandle(uint dwClientVersion, IntPtr pReserved, out uint pdwNegotiatedVersion, out IntPtr phClientHandle);

        [DllImport("wlanapi.dll")]
        private static extern uint WlanCloseHandle(IntPtr hClientHandle, IntPtr pReserved);

        [DllImport("wlanapi.dll")]
        private static extern uint WlanScan(IntPtr hClientHandle, ref Guid pInterfaceGuid, IntPtr pDot11Ssid, IntPtr pIeData, IntPtr pReserved);

        [DllImport("wlanapi.dll")]
        private static extern uint WlanGetAvailableNetworkList(IntPtr hClientHandle, ref Guid pInterfaceGuid, uint dwFlags, IntPtr pReserved, out IntPtr ppAvailableNetworkList);

        [DllImport("wlanapi.dll")]
        private static extern void WlanFreeMemory(IntPtr pMemory);

        [DllImport("wlanapi.dll")]
        private static extern uint WlanSetProfile(IntPtr hClientHandle, ref Guid pInterfaceGuid, uint dwFlags, string strProfileXml, string strAllUserProfileSecurity, bool bOverwrite, IntPtr pReserved, out uint pdwReasonCode);

        [DllImport("wlanapi.dll")]
        private static extern uint WlanConnect(IntPtr hClientHandle, ref Guid pInterfaceGuid, ref WLAN_CONNECTION_PARAMETERS pConnectionParameters, IntPtr pReserved);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct WLAN_AVAILABLE_NETWORK_LIST
        {
            public uint dwNumberOfItems;
            public uint dwIndex;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct WLAN_AVAILABLE_NETWORK
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
            public string strProfileName;
            public DOT11_SSID dot11Ssid;
            public DOT11_BSS_TYPE dot11BssType;
            public uint uNumberOfBssids;
            public bool bNetworkConnectable;
            public uint wlanNotConnectableReason;
            public uint uNumberOfPhyTypes;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 8)]
            public DOT11_PHY_TYPE[] dot11PhyTypes;
            public bool bMorePhyTypes;
            public uint wlanSignalQuality;
            public bool bSecurityEnabled;
            public DOT11_AUTH_ALGORITHM dot11DefaultAuthAlgorithm;
            public DOT11_CIPHER_ALGORITHM dot11DefaultCipherAlgorithm;
            public uint dwFlags;
            public uint dwReserved;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DOT11_SSID
        {
            public uint SSIDLength;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
            public byte[] SSID;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct WLAN_CONNECTION_PARAMETERS
        {
            public WLAN_CONNECTION_MODE wlanConnectionMode;
            [MarshalAs(UnmanagedType.LPWStr)]
            public string strProfile;
            public IntPtr pDot11Ssid;
            public IntPtr pDesiredBssidList;
            public DOT11_BSS_TYPE dot11BssType;
            public uint dwFlags;
        }

        private enum WLAN_CONNECTION_MODE
        {
            wlan_connection_mode_profile,
            wlan_connection_mode_temporary_profile,
            wlan_connection_mode_discovery_secure,
            wlan_connection_mode_discovery_unsecure,
            wlan_connection_mode_auto,
            wlan_connection_mode_invalid
        }

        private enum DOT11_BSS_TYPE
        {
            dot11_BSS_type_infrastructure = 1,
            dot11_BSS_type_independent = 2,
            dot11_BSS_type_any = 3
        }

        private enum DOT11_PHY_TYPE : uint
        {
            dot11_phy_type_unknown = 0,
            dot11_phy_type_any = 0,
            dot11_phy_type_fhss = 1,
            dot11_phy_type_dsss = 2,
            dot11_phy_type_irbaseband = 3,
            dot11_phy_type_ofdm = 4,
            dot11_phy_type_hrdsss = 5,
            dot11_phy_type_erp = 6,
            dot11_phy_type_ht = 7,
            dot11_phy_type_vht = 8,
            dot11_phy_type_IHV_start = 0x80000000,
            dot11_phy_type_IHV_end = 0xffffffff
        }

        private enum DOT11_AUTH_ALGORITHM : uint
        {
            DOT11_AUTH_ALGO_80211_OPEN = 1,
            DOT11_AUTH_ALGO_80211_SHARED_KEY = 2,
            DOT11_AUTH_ALGO_WPA = 3,
            DOT11_AUTH_ALGO_WPA_PSK = 4,
            DOT11_AUTH_ALGO_WPA_NONE = 5,
            DOT11_AUTH_ALGO_RSNA = 6,
            DOT11_AUTH_ALGO_RSNA_PSK = 7,
            DOT11_AUTH_ALGO_WPA2 = 6,
            DOT11_AUTH_ALGO_WPA2_PSK = 7,
            DOT11_AUTH_ALGO_WPA3_SAE = 9,
            DOT11_AUTH_ALGO_IHV_START = 0x80000000,
            DOT11_AUTH_ALGO_IHV_END = 0xffffffff
        }

        private enum DOT11_CIPHER_ALGORITHM : uint
        {
            DOT11_CIPHER_ALGO_NONE = 0x00,
            DOT11_CIPHER_ALGO_WEP40 = 0x01,
            DOT11_CIPHER_ALGO_TKIP = 0x02,
            DOT11_CIPHER_ALGO_CCMP = 0x04,
            DOT11_CIPHER_ALGO_WEP104 = 0x05,
            DOT11_CIPHER_ALGO_WPA_USE_GROUP = 0x100,
            DOT11_CIPHER_ALGO_RSN_USE_GROUP = 0x100,
            DOT11_CIPHER_ALGO_WEP = 0x101,
            DOT11_CIPHER_ALGO_IHV_START = 0x80000000,
            DOT11_CIPHER_ALGO_IHV_END = 0xffffffff
        }

        #endregion
    }
}
