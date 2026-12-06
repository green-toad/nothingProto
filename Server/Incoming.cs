using System;
using System.Net.Sockets;
using System.Runtime.Serialization.Formatters;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;

using NetDriver.AD;
using Nothing.Message;



namespace Nothing.Server
{
    internal class Listener : IAsyncDisposable
    {
        private Socket _socket;
        private readonly Networker _networker;
        private readonly DisconnectLink _disconnect;

        private readonly CancellationTokenSource _cts = new();
        private readonly Task _handleIncoming;

        private readonly Channel<Cat> _incomingCats = Channel.CreateUnbounded<Cat>();
        public readonly Channel<byte[]> OutputMessage = Channel.CreateUnbounded<byte[]>();

        private readonly Func<byte[], Task> _acceptTarget;
        private readonly Func<Guid, byte[], Task> _stepOne;
        private readonly Func<Guid, byte[], Task> _stepTwo;

        public Listener(
            Socket socket,
            DisconnectLink disconnect,
            Func<byte[], Task> acceptTarget,
            Func<Guid, byte[], Task> stepOne,
            Func<Guid, byte[], Task> stepTwo
        )
        {
            _socket = socket;
            _disconnect = disconnect;

            _handleIncoming = Task.Run(AcceptingMessages);

            _acceptTarget = acceptTarget;
            _stepOne = stepOne;
            _stepTwo = stepTwo;

            _networker = new(_socket, _disconnect, (Cat data) => { _incomingCats.Writer.WriteAsync(data); });
        }

        private async Task AcceptingMessages()
        {
            await foreach (var result in _incomingCats.Reader.ReadAllAsync())
            {
                var message = Box.Unpack(result.body.content);

                Console.Write("поймал что то (server)\n");
                Console.Write($"сообщение формата {message.type}\n");

                switch (message.type)
                {
                    case Box.Type.Meat:
                        await OutputMessage.Writer.WriteAsync(message.content);
                        break;
                    case Box.Type.Target:
                        try
                        {
                            await _acceptTarget(message.content);
                        }
                        catch
                        {
                            _disconnect(_socket);
                        }
                        break;
                    case Box.Type.FirstConfigurationKey:
                        try
                        {
                            await _stepOne(result.head.uid, message.content);
                        }
                        catch
                        {
                            _disconnect(_socket);
                        }
                        break;
                    case Box.Type.SecondConfigurationKey:
                        try
                        {
                            await _stepTwo(result.head.uid, message.content);
                        }
                        catch
                        {
                            _disconnect(_socket);
                        }
                        break;
                    case Box.Type.Disconnect:
                        _disconnect(_socket);
                        break;
                }
            }
        }

        public async Task SendResultData(byte[] result)
        {
            await _networker.Send(Cat.Create(result, Cat.Type.Single));
        }

        public async Task Answer(Guid frameuid, byte[] content)
        {
            await _networker.Send(Cat.Create(content, Cat.Type.Answer, frameuid));
        }

        public async ValueTask DisposeAsync()
        {
            _cts.Cancel();

            await _handleIncoming;
            await _socket.DisconnectAsync(false);
            _socket.Dispose();
            Console.Write("нетворкер точно убит!\n");
            await _networker.DisposeAsync();
            OutputMessage.Writer.Complete();

            _cts.Dispose();
        }
    }
}
