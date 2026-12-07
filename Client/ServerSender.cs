using System;
using System.Net.Sockets;
using System.Threading.Tasks;
using NetDriver.AD;
using Nothing.Common;
using Nothing.Message;

namespace Nothing.Client
{
    internal sealed class ServerSender : NetLinkBase
    {
        public ServerSender(Socket socket, Encrypt encrypt, Decrypt decrypt, DisconnectLink disconnect) : base(socket, encrypt, decrypt, disconnect) { }

        protected override Task HandleControlAsync(Guid uid, Box message)
        {
            Console.Write($"клиент проигнорировал служебное сообщение {message.type}\n");
            return Task.CompletedTask;
        }
    }
}
