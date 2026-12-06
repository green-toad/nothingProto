using System;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using NetDriver.AD;
using Nothing.Message;

namespace Nothing.Client
{
    internal class ServerSender : IAsyncDisposable
    {
        private readonly Networker _networker;
        private readonly DisconnectLink _disconnect;
        private readonly CatRetrievalEvent _incomingEvent;
        private readonly Socket _socket;

        private readonly CancellationTokenSource _cts = new();
        private readonly Task _handleIncoming;

        private readonly Channel<Cat> _incomingCats = Channel.CreateUnbounded<Cat>();
        public readonly Channel<byte[]> OutFromServer = Channel.CreateUnbounded<byte[]>();

        public ServerSender(DisconnectLink disconnect, Socket socket)
        {
            Console.Write("начинаем создоваться\n");
            _disconnect = disconnect;
            _incomingEvent = (Cat data) => { _incomingCats.Writer.WriteAsync(data); };
            _socket = socket;
            _networker = new(_socket, _disconnect, _incomingEvent);
            _handleIncoming = Task.Run(IncomingAccepter);
            Console.Write("создались\n");
        }

        public async Task SendToServer(byte[] content)
        {
            await _networker.Send(Cat.Create(content, Cat.Type.Single));
        }

        public async Task<byte[]?> SendWithAnswer(byte[] content)
        {
            var res = await _networker.Send(Cat.Create(content, Cat.Type.Request));
            if (res != null) return res.body.content;
            return null;
        }

        private async Task IncomingAccepter()
        {
            await foreach (var result in _incomingCats.Reader.ReadAllAsync())
            {
                Console.Write("в меня что то вошло!\n");

                var message = Box.Unpack(result.body.content);

                Console.Write("поймал что то (client)\n");
                Console.Write($"сообщение формата {message.type}\n");

                switch (message.type)
                {
                    case Box.Type.Meat:
                        await OutFromServer.Writer.WriteAsync(message.content, _cts.Token);
                        break;
                    case Box.Type.Disconnect:
                        _disconnect(_socket);
                        break;
                }
            }
        }

        public async ValueTask DisposeAsync()
        {
            try
            {
                Console.Write("уничтожаемся\n");
                _cts.Cancel();

                Console.Write("нетворкер точно убит!\n");
                await _networker.DisposeAsync();
                await _handleIncoming;
                await _socket.DisconnectAsync(false);
                _socket.Dispose();
                OutFromServer.Writer.Complete();

                _cts.Dispose();
            }
            catch {}
        }
    }
}
