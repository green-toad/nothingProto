using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using AVcontrol;
using NetDriver.AD;
using Nothing.Common;
using Nothing.Loger;

namespace Nothing.Server
{
    internal sealed class Bridge : BridgeBase
    {
        public Bridge(Socket socket, DisconnectLink disconnect, LoggerDevice logger) : base(socket, disconnect, logger) { }

        protected override NetLinkBase CreateLink(Socket socket, DisconnectLink disconnect)
            => new Listener(socket, disconnect, Sym.Encrypt, Sym.Decrypt, AcceptTarget, FirstEncryptInitalizeStep, SecondEncryptInitalizeStep, logger);

        protected override Task OnInitializeAsync(CancellationToken ct) => Task.CompletedTask;

        private async Task AcceptTarget(byte[] target)
        {
            if (target.Length != 6)
                throw new InvalidOperationException("не подходящий формат адреса");

            UInt16 port = FromBinary.LittleEndian<UInt16>(target.AsSpan(0, 2));
            IPAddress addr = new IPAddress(target.AsSpan(2, 4));
            logger.Log(this, $"настройка таргета -- {addr} : {port}");

            var sender = await EndpointSender.ConnectAsync(new IPEndPoint(addr, port), Token, logger);
            try
            {
                AttachEndpoint(sender);
            }
            catch
            {
                await sender.DisposeAsync();
                throw;
            }
            StartPumps();
        }

        private async Task FirstEncryptInitalizeStep(Guid uid, byte[] message)
        {
            logger.Log(this, "пытаемся обработать пришедший первый ключь");
            Asym.ComputeSharedSecret(message);
            logger.Log(this, "обработали первый ключь, отвечаем");
            await Link.Answer(uid, Asym.GetPublicKey());
        }

        private async Task SecondEncryptInitalizeStep(Guid uid, byte[] secondData)
        {
            logger.Log(this, "начинаем работу со вторым ключем");
            Sym.ImportKey(Asym.DecryptData(secondData));
            logger.Log(this, "заканчиваем работу, отправляем подтверждение");
            await Link.Answer(uid, [0, 0]);
            logger.Log(this, "получили подтверждение, активируем шифрование");
        }
    }
}
