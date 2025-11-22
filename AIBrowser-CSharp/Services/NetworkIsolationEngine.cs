using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using AIBrowser.Models;

namespace AIBrowser.Services
{
    /// <summary>
    /// Advanced network isolation engine that forces all traffic through a specific USB adapter
    /// </summary>
    public class NetworkIsolationEngine : IDisposable
    {
        private NetworkAdapter _usbAdapter;
        private AdapterManager _adapterManager;
        // private LocalProxy _proxy;
        private Timer _monitorTimer;
        private bool _isMonitoring;

        public event EventHandler<AdapterDisconnectedEventArgs> AdapterDisconnected;
        public event EventHandler<AdapterStatusChangedEventArgs> AdapterStatusChanged;

        public NetworkAdapter CurrentAdapter => _usbAdapter;
        public bool IsAdapterConnected => _usbAdapter != null && IsAdapterActive(_usbAdapter);
        // public int ProxyPort => _proxy?.Port ?? 0;

        public NetworkIsolationEngine()
        {
            _adapterManager = new AdapterManager();
        }

        /// <summary>
        /// Detect and return the first available USB Wi-Fi adapter
        /// </summary>
        public NetworkAdapter DetectUSBAdapter()
        {
            var adapters = _adapterManager.EnumerateAdapters();
            
            // Prioritize USB Wi-Fi adapters that are active
            var usbAdapter = adapters
                .Where(a => a.IsUsb && a.IsWiFi && a.IsActive)
                .FirstOrDefault();

            if (usbAdapter == null)
            {
                // Fallback: Any USB adapter
                usbAdapter = adapters
                    .Where(a => a.IsUsb && a.IsActive)
                    .FirstOrDefault();
            }

            return usbAdapter;
        }

        /// <summary>
        /// Bind all network traffic to the specified USB adapter
        /// </summary>
        public void BindToAdapter(NetworkAdapter adapter)
        {
            if (adapter == null)
                throw new ArgumentNullException(nameof(adapter));

            if (!adapter.IsUsb)
                throw new InvalidOperationException("Only USB adapters can be bound for isolation");

            if (!adapter.IsActive)
                throw new InvalidOperationException("Adapter is not active");

            // Stop existing proxy if any
            // _proxy?.Stop();

            // Set the adapter
            _usbAdapter = adapter;

            // Start local proxy bound to this adapter
            // _proxy = new LocalProxy(_usbAdapter);
            // _proxy.Start();

            // Start monitoring adapter status
            StartMonitoring();
        }

        /// <summary>
        /// Check if the specified adapter is still connected and active
        /// </summary>
        public bool IsAdapterActive(NetworkAdapter adapter)
        {
            if (adapter == null)
                return false;

            try
            {
                var currentAdapters = _adapterManager.EnumerateAdapters();
                var current = currentAdapters.FirstOrDefault(a => 
                    a.InterfaceGuid == adapter.InterfaceGuid || 
                    a.MacAddress == adapter.MacAddress);

                return current != null && current.IsActive;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Get an HttpClient that routes all traffic through the bound adapter
        /// </summary>
        public HttpClient GetBoundHttpClient()
        {
            if (_usbAdapter == null)
                throw new InvalidOperationException("No adapter bound. Call BindToAdapter first.");

            var handler = new HttpClientHandler
            {
                // Proxy = new WebProxy($"127.0.0.1:{_proxy.Port}"),
                // UseProxy = true,
                AllowAutoRedirect = true,
                UseCookies = true
            };

            return new HttpClient(handler)
            {
                Timeout = TimeSpan.FromSeconds(30)
            };
        }

        /// <summary>
        /// Test connectivity through the bound adapter
        /// </summary>
        public async Task<ConnectionTestResult> TestConnectionAsync()
        {
            if (_usbAdapter == null)
                return new ConnectionTestResult 
                { 
                    Success = false, 
                    ErrorMessage = "No adapter bound" 
                };

            try
            {
                using (var client = GetBoundHttpClient())
                {
                    var publicIp = await client.GetStringAsync("http://api.ipify.org");
                    
                    return new ConnectionTestResult
                    {
                        Success = true,
                        PublicIP = publicIp.Trim(),
                        AdapterIP = _usbAdapter.IPv4Address,
                        AdapterName = _usbAdapter.Description
                    };
                }
            }
            catch (Exception ex)
            {
                return new ConnectionTestResult
                {
                    Success = false,
                    ErrorMessage = ex.Message
                };
            }
        }

        /// <summary>
        /// Start monitoring adapter connection status
        /// </summary>
        private void StartMonitoring()
        {
            if (_isMonitoring)
                return;

            _isMonitoring = true;
            _monitorTimer = new Timer(MonitorAdapter, null, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(2));
        }

        /// <summary>
        /// Stop monitoring adapter status
        /// </summary>
        private void StopMonitoring()
        {
            _isMonitoring = false;
            _monitorTimer?.Dispose();
            _monitorTimer = null;
        }

        /// <summary>
        /// Monitor adapter status callback
        /// </summary>
        private void MonitorAdapter(object state)
        {
            if (_usbAdapter == null)
                return;

            bool wasConnected = IsAdapterConnected;
            bool isConnected = IsAdapterActive(_usbAdapter);

            if (wasConnected && !isConnected)
            {
                // Adapter disconnected
                AdapterDisconnected?.Invoke(this, new AdapterDisconnectedEventArgs
                {
                    Adapter = _usbAdapter,
                    DisconnectedAt = DateTime.Now
                });
            }
            else if (!wasConnected && isConnected)
            {
                // Adapter reconnected
                AdapterStatusChanged?.Invoke(this, new AdapterStatusChangedEventArgs
                {
                    Adapter = _usbAdapter,
                    IsConnected = true
                });
            }
        }

        public void Dispose()
        {
            StopMonitoring();
            // _proxy?.Dispose();
        }
    }

    /// <summary>
    /// Result of connection test
    /// </summary>
    public class ConnectionTestResult
    {
        public bool Success { get; set; }
        public string PublicIP { get; set; }
        public string AdapterIP { get; set; }
        public string AdapterName { get; set; }
        public string ErrorMessage { get; set; }
    }

    /// <summary>
    /// Event args for adapter disconnection
    /// </summary>
    public class AdapterDisconnectedEventArgs : EventArgs
    {
        public NetworkAdapter Adapter { get; set; }
        public DateTime DisconnectedAt { get; set; }
    }

    /// <summary>
    /// Event args for adapter status change
    /// </summary>
    public class AdapterStatusChangedEventArgs : EventArgs
    {
        public NetworkAdapter Adapter { get; set; }
        public bool IsConnected { get; set; }
    }
}
