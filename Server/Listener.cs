using System;
using System.Net.Sockets;
using System.Threading.Tasks;
using NetDriver.AD;
using Nothing.Common;
using Nothing.Message;

namespace Nothing.Server
{
    /// <summary>Сетевая сторона сервера: общается с клиентом, диспетчеризует служебные сообщения в колбэки моста.</summary>
    internal sealed class Listener : NetLinkBase
    {
        private readonly Func<byte[], Task> _acceptTarget;
        private readonly Func<Guid, byte[], Task> _stepOne;
        private readonly Func<Guid, byte[], Task> _stepTwo;

        public Listener(
            Socket socket,
            DisconnectLink disconnect,
            Func<byte[], Task> acceptTarget,
            Func<Guid, byte[], Task> stepOne,
            Func<Guid, byte[], Task> stepTwo) : base(socket, disconnect)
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

        // Собственных ресурсов сверх базовых нет — DisposeAsync базового класса достаточно.
    }
}
