using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace UsbOnlyAIBrowser.Services
{
    // Simple HTTP/HTTPS proxy. For HTTPS uses CONNECT and then bridges streams.
    // For HTTP, forwards requests to destination and relays responses. All outbound
    // sockets are bound to the selected adapter IP via NetworkBindingEngine.
    public class ProxyEngine
    {
        private readonly Func<string, bool> _isHostAllowed;
        private TcpListener? _listener;
        private CancellationTokenSource? _cts;
        private readonly IPAddress _bindAddress;
        private readonly int _port;
        private readonly IPAddress? _dnsServer;

        public int Port => _port;
        public IPAddress BindAddress => _bindAddress;

        public ProxyEngine(IPAddress bindAddress, int port, Func<string, bool> isHostAllowed, IPAddress? dnsServer)
        {
            _bindAddress = bindAddress;
            _port = port;
            _isHostAllowed = isHostAllowed;
            _dnsServer = dnsServer;
        }

        public void Start()
        {
            Stop();
            _cts = new CancellationTokenSource();
            _listener = new TcpListener(new IPEndPoint(_bindAddress, _port));
            _listener.Server.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            _listener.Start(200);
            _ = AcceptLoopAsync(_cts.Token);
        }

        public void Stop()
        {
            try { _cts?.Cancel(); } catch { }
            try { _listener?.Stop(); } catch { }
            _cts = null;
            _listener = null;
        }

        private async Task AcceptLoopAsync(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                TcpClient? client = null;
                try
                {
                    client = await _listener!.AcceptTcpClientAsync(ct);
                    _ = HandleClientAsync(client, ct);
                }
                catch (OperationCanceledException)
                {
                    client?.Close();
                    break;
                }
                catch
                {
                    client?.Close();
                }
            }
        }

        private static async Task ConsumeHeadersAsync(StreamReader reader)
        {
            string? line;
            while (!string.IsNullOrEmpty(line = await reader.ReadLineAsync())) { }
        }

        private static async Task<Dictionary<string,string>> ReadHeadersAsync(StreamReader reader)
        {
            var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string? line;
            while (!string.IsNullOrEmpty(line = await reader.ReadLineAsync()))
            {
                var idx = line.IndexOf(':');
                if (idx > 0)
                {
                    var key = line.Substring(0, idx).Trim();
                    var val = line.Substring(idx + 1).Trim();
                    dict[key] = val;
                }
            }
            return dict;
        }

        private static async Task BridgeAsync(Stream a, Stream b, CancellationToken ct)
        {
            var t1 = a.CopyToAsync(b, 81920, ct);
            var t2 = b.CopyToAsync(a, 81920, ct);
            await Task.WhenAny(t1, t2);
        }

        private async Task HandleClientAsync(TcpClient client, CancellationToken ct)
        {
            using (client)
            using (var stream = client.GetStream())
            using (var reader = new StreamReader(stream, Encoding.ASCII, detectEncodingFromByteOrderMarks: false, bufferSize: 8192, leaveOpen: true))
            using (var writer = new StreamWriter(stream, new UTF8Encoding(false)) { NewLine = "\r\n", AutoFlush = true })
            {
                // Read request line
                string? requestLine = await reader.ReadLineAsync();
                if (string.IsNullOrWhiteSpace(requestLine)) return;
                var parts = requestLine.Split(' ');
                if (parts.Length < 2) return;
                string method = parts[0].ToUpperInvariant();

                if (method == "CONNECT")
                {
                    var hostPort = parts[1];
                    var hp = hostPort.Split(':');
                    var host = hp[0];
                    int port = hp.Length > 1 && int.TryParse(hp[1], out var p) ? p : 443;

                    if (!_isHostAllowed(host))
                    {
                        await writer.WriteAsync("HTTP/1.1 403 Forbidden\r\nContent-Type: text/html; charset=utf-8\r\nContent-Length: 35\r\n\r\nOnly AI chat websites are allowed.");
                        return;
                    }

                    await ConsumeHeadersAsync(reader);

                    var resolved = _dnsServer != null ? await DnsResolver.ResolveAAsync(host, _dnsServer, _bindAddress, 3000, ct) : Array.Empty<IPAddress>();
                    var sock = await NetworkBindingEngine.ConnectBoundAsync(host, port, _bindAddress, resolved, _dnsServer, ct);
                    using var remote = new NetworkStream(sock, ownsSocket: true);

                    await writer.WriteAsync("HTTP/1.1 200 Connection Established\r\n\r\n");
                    await writer.FlushAsync();
                    await BridgeAsync(stream, remote, ct);
                    return;
                }
                else
                {
                    // Expect absolute-form URL for proxy requests
                    // Example: GET http://example.com/path HTTP/1.1
                    string url = parts[1];
                    if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
                    {
                        await writer.WriteAsync("HTTP/1.1 400 Bad Request\r\n\r\n");
                        return;
                    }

                    var host = uri.Host;
                    int port = uri.Port > 0 ? uri.Port : (uri.Scheme == "https" ? 443 : 80);

                    if (!_isHostAllowed(host))
                    {
                        await writer.WriteAsync("HTTP/1.1 403 Forbidden\r\nContent-Type: text/html; charset=utf-8\r\nContent-Length: 35\r\n\r\nOnly AI chat websites are allowed.");
                        return;
                    }

                    var headers = await ReadHeadersAsync(reader);
                    // Build request line with origin-form path for upstream server
                    var path = string.IsNullOrEmpty(uri.PathAndQuery) ? "/" : uri.PathAndQuery;
                    var upstreamLine = method + " " + path + " HTTP/1.1\r\n";

                    var resolved = _dnsServer != null ? await DnsResolver.ResolveAAsync(host, _dnsServer, _bindAddress, 3000, ct) : Array.Empty<IPAddress>();
                    var sock = await NetworkBindingEngine.ConnectBoundAsync(host, port, _bindAddress, resolved, _dnsServer, ct);
                    using var remote = new NetworkStream(sock, ownsSocket: true);
                    using var remoteWriter = new StreamWriter(remote, new UTF8Encoding(false)) { NewLine = "\r\n", AutoFlush = true };

                    await remoteWriter.WriteAsync(upstreamLine);
                    if (!headers.ContainsKey("Host")) headers["Host"] = host + (uri.IsDefaultPort ? string.Empty : ":" + uri.Port);
                    // Remove Proxy-Connection
                    headers.Remove("Proxy-Connection");
                    foreach (var kv in headers)
                    {
                        await remoteWriter.WriteAsync(kv.Key + ": " + kv.Value + "\r\n");
                    }
                    await remoteWriter.WriteAsync("\r\n");
                    await remoteWriter.FlushAsync();

                    // If there is a request body, pipe remaining client stream to remote until EOF
                    // then copy response back. For simplicity, we just bridge both ways now.
                    await BridgeAsync(stream, remote, ct);
                }
            }
        }
    }
}
