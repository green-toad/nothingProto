using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Nothing.Common;

namespace Nothing.Client
{
    public class Client : PresenterBase
    {
        private readonly TcpListener _listener;
        private readonly string _target;

        public Client(string target)
        {
            _target = target;

            _listener = new TcpListener(IPAddress.Parse(ProtocolConstants.LocalSocksAddress), ProtocolConstants.LocalSocksPort);
            _listener.Start();

            Start();
        }

        protected override async Task<ConnectionEntry> AcceptConnectionAsync(CancellationToken ct)
        {
            var local = await _listener.AcceptTcpClientAsync(ct);
            Socket? tunnel = null;
            try
            {
                tunnel = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                var bridge = new Bridge(tunnel, local, _target, RequestDisconnect, logger);
                return new ConnectionEntry(tunnel, bridge, [tunnel, local]);
            }
            catch
            {
                tunnel?.Dispose();
                local.Dispose();
                throw;
            }
        }

        public override async ValueTask DisposeAsync()
        {
            await base.DisposeAsync();   // сначала все соединения и фоновые задачи
            _listener.Stop();            // потом собственный слушатель
        }
    }
}
