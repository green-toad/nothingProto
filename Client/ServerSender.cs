using System;
using System.Net.Sockets;
using System.Threading.Tasks;
using NetDriver.AD;
using Nothing.Common;
using Nothing.Loger;
using Nothing.Message;

namespace Nothing.Client
{
    internal sealed class ServerSender : NetLinkBase
    {
        public ServerSender(Socket socket, Encrypt encrypt, Decrypt decrypt, DisconnectLink disconnect, LoggerDevice logger) : base(socket, encrypt, decrypt, disconnect, logger) { }

        protected override Task HandleControlAsync(Guid uid, Box message)
        {
            logger.Log(this, $"клиент проигнорировал служебное сообщение {message.type}");
            return Task.CompletedTask;
        }
    }
}
