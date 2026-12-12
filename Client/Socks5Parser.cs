using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Nothing.Common;
using Nothing.Loger;

namespace Nothing.Client
{
    internal sealed class Socks5Parser : EndpointBase
    {
        private readonly Func<IPEndPoint, Task> _onTarget;

        public Socks5Parser(TcpClient client, Func<IPEndPoint, Task> onTarget, LoggerDevice logger)
            : base(new NetworkStream(client.Client, ownsSocket: false), logger)
        {
            _onTarget = onTarget;
        }

        public async Task InitializeAsync(CancellationToken ct)
        {
            byte[] header = new byte[2];
            await Stream.ReadExactlyAsync(header, ct);
            if (header[0] != 5) throw new InvalidOperationException($"Expected SOCKS5, got {header[0]}");

            byte[] methods = new byte[header[1]];
            await Stream.ReadExactlyAsync(methods, ct);

            if (Array.IndexOf(methods, (byte)0) < 0)
            {
                await Stream.WriteAsync(new byte[] { 5, 0xFF }, ct);
                throw new InvalidOperationException("No acceptable authentication method");
            }
            await Stream.WriteAsync(new byte[] { 5, 0 }, ct);

            byte[] request = new byte[4];
            await Stream.ReadExactlyAsync(request, ct);
            if (request[0] != 5) throw new InvalidOperationException("wrong request version");
            if (request[1] != 1) throw new InvalidOperationException($"CONNECT (1) != {request[1]}");

            IPAddress host;
            switch (request[3])
            {
                case 1:
                    byte[] ipv4 = new byte[4];
                    await Stream.ReadExactlyAsync(ipv4, ct);
                    host = new IPAddress(ipv4);
                    break;
                case 3:
                    throw new NotSupportedException("domain names (ATYP=3) не поддерживаются");
                case 4:
                    byte[] ipv6 = new byte[16];
                    await Stream.ReadExactlyAsync(ipv6, ct);
                    host = new IPAddress(ipv6);
                    break;
                default:
                    throw new InvalidOperationException($"unknown ATYP: {request[3]}");
            }

            byte[] portBytes = new byte[2];
            await Stream.ReadExactlyAsync(portBytes, ct);
            int port = (portBytes[0] << 8) | portBytes[1];

            await _onTarget(new IPEndPoint(host, port));

            await Stream.WriteAsync(new byte[] { 5, 0, 0, 1, 0, 0, 0, 0, 0, 0 }, ct);

            StartReading();
        }
    }
}
