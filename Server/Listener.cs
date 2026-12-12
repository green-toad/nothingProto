using System;
using System.Net.Sockets;
using System.Threading.Tasks;
using NetDriver.AD;
using Nothing.Common;
using Nothing.Loger;
using Nothing.Message;

namespace Nothing.Server
{
    internal sealed class Listener : NetLinkBase
    {
        private readonly Func<byte[], Task> _acceptTarget;
        private readonly Func<Guid, byte[], Task> _stepOne;
        private readonly Func<Guid, byte[], Task> _stepTwo;

        public Listener(
            Socket socket,
            DisconnectLink disconnect,
            Encrypt encrypt,
            Decrypt decrypt,
            Func<byte[], Task> acceptTarget,
            Func<Guid, byte[], Task> stepOne,
            Func<Guid, byte[], Task> stepTwo,
            LoggerDevice logger) : base(socket, encrypt, decrypt, disconnect, logger)
        {
            _acceptTarget = acceptTarget;
            _stepOne = stepOne;
            _stepTwo = stepTwo;
        }

        // Исключения из колбэков база превращает в disconnect.
        protected override Task HandleControlAsync(Guid uid, Box message) => message.type switch
        {
            Box.Type.Target => _acceptTarget(message.content),
            Box.Type.FirstConfigurationKey => _stepOne(uid, message.content),
            Box.Type.SecondConfigurationKey => _stepTwo(uid, message.content),
            _ => Task.CompletedTask
        };
    }
}
