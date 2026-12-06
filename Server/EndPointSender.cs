using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Nothing.Common;

namespace Nothing.Server
{
    internal sealed class EndpointSender : EndpointBase
    {
        private readonly TcpClient _client;

        private EndpointSender(TcpClient client) : base(client.GetStream())
        {
            _client = client;
            StartReading();
        }

        public static async Task<EndpointSender> ConnectAsync(IPEndPoint target, CancellationToken ct)
        {
            var client = new TcpClient();
            try
            {
                await client.ConnectAsync(target, ct);
                return new EndpointSender(client);
            }
            catch
            {
                client.Dispose();
                throw;
            }
        }

        public override async ValueTask DisposeAsync()
        {
            await base.DisposeAsync();
            _client.Dispose();
        }
    }
}
