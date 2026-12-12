using System;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using NetDriver.AD;
using Nothing.Cryptography;
using Nothing.Loger;
using Nothing.Message;

namespace Nothing.Common
{
    internal abstract class BridgeBase : IBridge
    {
        private readonly CancellationTokenSource _cts = new();
        private readonly DisconnectLink _disconnect;

        private volatile NetLinkBase? _link;
        private volatile EndpointBase? _endpoint;

        private Task _toNetwork = Task.CompletedTask;
        private Task _fromNetwork = Task.CompletedTask;
        private Task _initTask = Task.CompletedTask;

        private volatile bool _closing;
        private int _disposed;

        protected Socket TunnelSocket { get; }
        protected X25519_Device Asym { get; } = new();
        protected SymCryptoDevice Sym { get; } = new();
        protected CancellationToken Token => _cts.Token;
        protected readonly LogerDevice logger;

        protected NetLinkBase Link =>
            _link ?? throw new InvalidOperationException("Link ещё не создан (вызови InitializeAsync).");

        protected BridgeBase(Socket tunnelSocket, DisconnectLink disconnect, LogerDevice logger)
        {
            TunnelSocket = tunnelSocket;
            _disconnect = disconnect;
            this.logger = logger;
        }

        protected abstract NetLinkBase CreateLink(Socket socket, DisconnectLink disconnect);

        protected abstract Task OnInitializeAsync(CancellationToken ct);

        public async Task InitializeAsync()
        {
            _initTask = InitializeCoreAsync();
            await _initTask;
        }

        private async Task InitializeCoreAsync()
        {
            var link = CreateLink(TunnelSocket, _disconnect);
            _link = link;
            link.Start();
            await OnInitializeAsync(_cts.Token);
        }

        protected void AttachEndpoint(EndpointBase endpoint)
        {
            if (_endpoint != null)
                throw new InvalidOperationException("Endpoint уже подключён.");
            _endpoint = endpoint;
        }

        protected void StartPumps()
        {
            var endpoint = _endpoint ?? throw new InvalidOperationException("Endpoint не подключён.");
            var link = Link;

            _toNetwork = Task.Run(() => PumpAsync(
                endpoint.Output,
                data => link.SendSingle(Box.Pack(new Box(data, Box.Type.Meat)))));

            _fromNetwork = Task.Run(() => PumpAsync(
                link.Output,
                data => endpoint.WriteAsync(data)));

            _ = endpoint.Completion.ContinueWith(
                _ => { if (!_closing) RequestDisconnect(); },
                TaskScheduler.Default);
        }

        protected void RequestDisconnect()
        {
            try { _disconnect(TunnelSocket); } catch { }
        }

        private async Task PumpAsync(ChannelReader<byte[]> source, Func<byte[], Task> sink)
        {
            try
            {
                await foreach (var data in source.ReadAllAsync(_cts.Token))
                    await sink(data);
            }
            catch (OperationCanceledException) { }
            catch (Exception e)
            {
                if (!_closing)
                {
                    logger.Error(this, e);
                    RequestDisconnect();
                }
            }
        }

        public async ValueTask DisposeAsync()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 1) return;
            _closing = true;

            var link = _link;
            if (link != null)
            {
                try
                {
                    await link.SendSingle(Box.Pack(new Box([], Box.Type.Disconnect)))
                              .WaitAsync(TimeSpan.FromSeconds(2));
                }
                catch { }
            }

            _cts.Cancel();

            try { await Task.WhenAll(_toNetwork, _fromNetwork); } catch { }

            var endpoint = _endpoint;
            if (endpoint != null) { try { await endpoint.DisposeAsync(); } catch { } }
            if (link != null) { try { await link.DisposeAsync(); } catch { } }

            try { await _initTask; } catch { }

            _cts.Dispose();
        }
    }
}
