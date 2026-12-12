using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Nothing.Common;
using Nothing.Loger;

namespace Nothing.Server
{
    internal sealed class EndpointSender : EndpointBase
    {
        private readonly TcpClient _client;

        private EndpointSender(TcpClient client, LoggerDevice logger) : base(client.GetStream(), logger)
        {
            _client = client;
            StartReading();
        }

        public static async Task<EndpointSender> ConnectAsync(IPEndPoint target, CancellationToken ct, LoggerDevice logger)
        {
            var client = new TcpClient();
            try
            {
                await client.ConnectAsync(target, ct);
                return new EndpointSender(client, logger);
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
