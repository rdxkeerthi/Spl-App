using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using AIBrowser.Models;

namespace AIBrowser.Services
{
    /// <summary>
    /// Binds all HTTP connections to a specific network adapter
    /// </summary>
    public class NetworkBindingEngine : IDisposable
    {
        private NetworkAdapter? _selectedAdapter;
        private readonly HttpClient _httpClient;
        private readonly SocketsHttpHandler _handler;

        public NetworkAdapter? SelectedAdapter
        {
            get => _selectedAdapter;
            set
            {
                _selectedAdapter = value;
                OnAdapterChanged();
            }
        }

        public NetworkBindingEngine()
        {
            _handler = new SocketsHttpHandler
            {
                ConnectCallback = ConnectCallback,
                PooledConnectionLifetime = TimeSpan.FromMinutes(5),
                AllowAutoRedirect = true,
                AutomaticDecompression = DecompressionMethods.All
            };

            _httpClient = new HttpClient(_handler)
            {
                Timeout = TimeSpan.FromSeconds(30)
            };
        }

        /// <summary>
        /// Custom connect callback that binds socket to selected adapter
        /// </summary>
        private async ValueTask<Stream> ConnectCallback(
            SocketsHttpConnectionContext context,
            CancellationToken cancellationToken)
        {
            if (_selectedAdapter == null || string.IsNullOrWhiteSpace(_selectedAdapter.IPv4Address))
            {
                throw new InvalidOperationException("No network adapter selected");
            }

            // Create socket
            var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp)
            {
                NoDelay = true
            };

            try
            {
                // Bind to selected adapter's local IP
                var localEndPoint = new IPEndPoint(IPAddress.Parse(_selectedAdapter.IPv4Address), 0);
                socket.Bind(localEndPoint);

                // Connect to remote endpoint
                await socket.ConnectAsync(context.DnsEndPoint, cancellationToken);

                // Return network stream
                return new NetworkStream(socket, ownsSocket: true);
            }
            catch
            {
                socket.Dispose();
                throw;
            }
        }

        /// <summary>
        /// Get HttpClient bound to selected adapter
        /// </summary>
        public HttpClient GetHttpClient()
        {
            if (_selectedAdapter == null)
            {
                throw new InvalidOperationException("No adapter selected. Please select an adapter first.");
            }

            return _httpClient;
        }

        /// <summary>
        /// Test connection through selected adapter
        /// </summary>
        public async Task<string> TestConnectionAsync()
        {
            if (_selectedAdapter == null)
            {
                throw new InvalidOperationException("No adapter selected");
            }

            try
            {
                var client = GetHttpClient();
                var response = await client.GetStringAsync("https://api.ipify.org");
                return response.Trim();
            }
            catch (Exception ex)
            {
                throw new Exception($"Connection test failed: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Ping a host through selected adapter
        /// </summary>
        public async Task<bool> PingAsync(string host, int timeout = 3000)
        {
            if (_selectedAdapter == null)
                return false;

            try
            {
                using var ping = new System.Net.NetworkInformation.Ping();
                var options = new System.Net.NetworkInformation.PingOptions
                {
                    DontFragment = true
                };

                // Note: Ping doesn't support binding to specific adapter in .NET
                // This is a limitation - we can only verify connectivity
                var reply = await ping.SendPingAsync(host, timeout);
                return reply.Status == System.Net.NetworkInformation.IPStatus.Success;
            }
            catch
            {
                return false;
            }
        }

        private void OnAdapterChanged()
        {
            Console.WriteLine($"Network binding changed to: {_selectedAdapter?.DisplayName ?? "None"}");
        }

        public void Dispose()
        {
            _httpClient?.Dispose();
            _handler?.Dispose();
        }
    }
}
