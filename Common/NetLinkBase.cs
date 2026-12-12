using System;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using NetDriver.AD;
using Nothing.Loger;
using Nothing.Message;

namespace Nothing.Common
{
    internal abstract class NetLinkBase : IAsyncDisposable
    {
        private readonly Socket _socket;
        private readonly DisconnectLink _disconnect;
        private readonly Networker _networker;

        private Task _handler = Task.CompletedTask;
        private readonly CancellationTokenSource _cts = new();

        private readonly Channel<Cat> _incoming = Channel.CreateUnbounded<Cat>();
        private readonly Channel<byte[]> _output = Channel.CreateUnbounded<byte[]>();

        private int _started;
        private int _disposed;

        protected readonly LoggerDevice logger;

        public ChannelReader<byte[]> Output => _output.Reader;

        protected NetLinkBase(Socket socket, Encrypt encrypt, Decrypt decrypt, DisconnectLink disconnect, LoggerDevice logger)
        {
            _socket = socket;
            _disconnect = disconnect;
            _networker = new Networker(socket, disconnect, (Cat data) => { _incoming.Writer.TryWrite(data); }, encrypt, decrypt, false);
            this.logger = logger;
        }

        public void Start()
        {
            if (Interlocked.Exchange(ref _started, 1) == 0)
                _handler = Task.Run(HandleIncomingAsync);
        }

        protected abstract Task HandleControlAsync(Guid uid, Box message);

        public async Task SendSingle(byte[] boxed)
        {
            await _networker.Send(Cat.Create(boxed, Cat.Type.Single));
        }

        public async Task<byte[]?> SendRequest(byte[] boxed)
        {
            var res = await _networker.Send(Cat.Create(boxed, Cat.Type.Request));
            return res?.body.content;
        }

        public async Task Answer(Guid requestUid, byte[] content)
        {
            await _networker.Send(Cat.Create(content, Cat.Type.Answer, requestUid));
        }

        private async Task HandleIncomingAsync()
        {
            try
            {
                await foreach (var cat in _incoming.Reader.ReadAllAsync(_cts.Token))
                {
                    try
                    {
                        var message = Box.Unpack(cat.body.content);
                        logger.Log(this, $"пришло сообщение формата {message.type}");

                        switch (message.type)
                        {
                            case Box.Type.Meat:
                                await _output.Writer.WriteAsync(message.content, _cts.Token);
                                break;
                            case Box.Type.Disconnect:
                                _disconnect(_socket);
                                break;
                            default:
                                await HandleControlAsync(cat.head.uid, message);
                                break;
                        }
                    }
                    catch (OperationCanceledException) { throw; }
                    catch (Exception e)
                    {
                        logger.Error(this, e);
                        _disconnect(_socket);
                    }
                }
            }
            catch (OperationCanceledException) { }
        }

        public async ValueTask DisposeAsync()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 1) return;

            _cts.Cancel();
            try { await _networker.DisposeAsync(); } catch { }
            _incoming.Writer.TryComplete();
            try { await _handler; } catch { }
            _output.Writer.TryComplete();
            _cts.Dispose();
        }
    }
}
