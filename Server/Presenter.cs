using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Nothing.Common;

namespace Nothing.Server
{
    public class Server : PresenterBase
    {
        private readonly Socket _listener;

        public Server()
        {
            _listener = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            _listener.Bind(new IPEndPoint(IPAddress.Any, ProtocolConstants.TunnelPort));
            _listener.Listen();

            Start();
        }

        protected override async Task<ConnectionEntry> AcceptConnectionAsync(CancellationToken ct)
        {
            var user = await _listener.AcceptAsync(ct);
            try
            {
                var bridge = new Bridge(user, RequestDisconnect, logger);
                return new ConnectionEntry(user, bridge, [user]);
            }
            catch
            {
                user.Dispose();
                throw;
            }
        }

        public override async ValueTask DisposeAsync()
        {
            await base.DisposeAsync();
            _listener.Dispose();
        }
    }
}
