using System;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace UsbOnlyAIBrowser.Services
{
    public static class NetworkBindingEngine
    {
        public static async Task<Socket> ConnectBoundAsync(string host, int port, IPAddress bindAddress, IPAddress[]? resolved = null, IPAddress? dnsServer = null, CancellationToken ct = default)
        {
            IPAddress[] targets = resolved ?? Array.Empty<IPAddress>();
            if (targets.Length == 0 && dnsServer != null)
            {
                targets = await DnsResolver.ResolveAAsync(host, dnsServer, bindAddress, 3000, ct);
            }
            if (targets.Length == 0)
            {
                // No DNS result; try parsing literal IP or fail
                if (!IPAddress.TryParse(host, out var literal))
                    throw new SocketException((int)SocketError.HostNotFound);
                targets = new[] { literal };
            }

            Exception? last = null;
            foreach (var ip in targets.Where(i => i.AddressFamily == AddressFamily.InterNetwork))
            {
                try
                {
                    var sock = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp)
                    {
                        NoDelay = true
                    };
                    sock.Bind(new IPEndPoint(bindAddress, 0));
                    using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                    cts.CancelAfter(TimeSpan.FromSeconds(8));
                    await sock.ConnectAsync(new IPEndPoint(ip, port), cts.Token);
                    return sock;
                }
                catch (Exception ex)
                {
                    last = ex;
                }
            }
            throw last ?? new SocketException((int)SocketError.HostUnreachable);
        }

        public static HttpClient CreateBoundHttpClient(IPAddress bindAddress, IPAddress? dnsServer)
        {
            var handler = new SocketsHttpHandler
            {
                AutomaticDecompression = System.Net.DecompressionMethods.All,
                AllowAutoRedirect = true,
                ConnectCallback = async (context, token) =>
                {
                    var host = context.DnsEndPoint.Host;
                    var port = context.DnsEndPoint.Port;
                    var resolved = dnsServer != null ? await DnsResolver.ResolveAAsync(host, dnsServer, bindAddress, 3000, token) : Array.Empty<IPAddress>();
                    var sock = await ConnectBoundAsync(host, port, bindAddress, resolved, dnsServer, token);
                    return new NetworkStream(sock, ownsSocket: true);
                }
            };
            return new HttpClient(handler, disposeHandler: true);
        }
    }
}
