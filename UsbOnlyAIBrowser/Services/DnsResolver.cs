using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace UsbOnlyAIBrowser.Services
{
    // Minimal A-record DNS resolver over UDP bound to a specific local IP and querying a specific DNS server
    public static class DnsResolver
    {
        public static async Task<IPAddress[]> ResolveAAsync(string host, IPAddress dnsServer, IPAddress bindLocalIp, int timeoutMs = 3000, CancellationToken ct = default)
        {
            if (IPAddress.TryParse(host, out var ip))
            {
                return new[] { ip };
            }

            var rnd = Random.Shared.Next(0, ushort.MaxValue);
            var id = (ushort)rnd;
            byte[] query = BuildQuery(id, host);

            using var udp = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            udp.Bind(new IPEndPoint(bindLocalIp, 0));
            var remote = new IPEndPoint(dnsServer, 53);

            _ = udp.SendToAsync(new ArraySegment<byte>(query), SocketFlags.None, remote);

            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(timeoutMs);

            var buf = new byte[2048];
            EndPoint any = new IPEndPoint(IPAddress.Any, 0);
            try
            {
                var res = await udp.ReceiveFromAsync(new ArraySegment<byte>(buf), SocketFlags.None, any, cts.Token);
                return ParseResponse(id, buf.AsSpan(0, res.ReceivedBytes));
            }
            catch
            {
                return Array.Empty<IPAddress>();
            }
        }

        private static byte[] BuildQuery(ushort id, string host)
        {
            var parts = host.Trim('.').Split('.', StringSplitOptions.RemoveEmptyEntries);
            var len = 12 + parts.Sum(p => p.Length + 1) + 1 + 4; // header + qname + null + qtype+qclass
            var buf = new byte[len];
            var span = buf.AsSpan();
            BinaryPrimitives.WriteUInt16BigEndian(span.Slice(0, 2), id);
            BinaryPrimitives.WriteUInt16BigEndian(span.Slice(2, 2), 0x0100); // recursion desired
            BinaryPrimitives.WriteUInt16BigEndian(span.Slice(4, 2), 1); // QDCOUNT
            // ANCOUNT, NSCOUNT, ARCOUNT already 0
            int offset = 12;
            foreach (var part in parts)
            {
                span[offset++] = (byte)part.Length;
                var bytes = System.Text.Encoding.ASCII.GetBytes(part);
                bytes.CopyTo(span.Slice(offset, bytes.Length));
                offset += bytes.Length;
            }
            span[offset++] = 0; // terminator
            BinaryPrimitives.WriteUInt16BigEndian(span.Slice(offset, 2), 1); // QTYPE A
            offset += 2;
            BinaryPrimitives.WriteUInt16BigEndian(span.Slice(offset, 2), 1); // QCLASS IN
            return buf;
        }

        private static IPAddress[] ParseResponse(ushort id, ReadOnlySpan<byte> span)
        {
            if (span.Length < 12) return Array.Empty<IPAddress>();
            if (BinaryPrimitives.ReadUInt16BigEndian(span.Slice(0, 2)) != id) return Array.Empty<IPAddress>();
            int qd = BinaryPrimitives.ReadUInt16BigEndian(span.Slice(4, 2));
            int an = BinaryPrimitives.ReadUInt16BigEndian(span.Slice(6, 2));
            int offset = 12;
            // Skip questions
            for (int i = 0; i < qd; i++)
            {
                SkipName(span, ref offset);
                offset += 4; // type+class
            }
            var list = new List<IPAddress>();
            for (int i = 0; i < an && offset + 10 <= span.Length; i++)
            {
                SkipName(span, ref offset);
                ushort type = BinaryPrimitives.ReadUInt16BigEndian(span.Slice(offset, 2));
                offset += 8; // type(2)+class(2)+ttl(4)
                ushort rdlen = BinaryPrimitives.ReadUInt16BigEndian(span.Slice(offset, 2));
                offset += 2;
                if (type == 1 && rdlen == 4 && offset + 4 <= span.Length) // A
                {
                    var ip = new IPAddress(span.Slice(offset, 4).ToArray());
                    list.Add(ip);
                }
                offset += rdlen;
            }
            return list.ToArray();
        }

        private static void SkipName(ReadOnlySpan<byte> span, ref int offset)
        {
            while (offset < span.Length)
            {
                byte len = span[offset++];
                if (len == 0) break;
                if ((len & 0xC0) == 0xC0)
                {
                    // pointer
                    offset++;
                    break;
                }
                offset += len;
            }
        }
    }
}
