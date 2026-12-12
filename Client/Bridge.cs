using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using AVcontrol;
using NetDriver.AD;
using Nothing.Common;
using Nothing.Loger;
using Nothing.Message;

namespace Nothing.Client
{
    internal sealed class Bridge : BridgeBase
    {
        private readonly string _serverAddress;
        private readonly Socks5Parser _parser;

        public Bridge(Socket tunnelSocket, TcpClient local, string serverAddress, DisconnectLink disconnect, LoggerDevice logger)
            : base(tunnelSocket, disconnect, logger)
        {
            _serverAddress = serverAddress;
            _parser = new Socks5Parser(local, SendTargetAsync, logger);
            AttachEndpoint(_parser);
        }

        protected override NetLinkBase CreateLink(Socket socket, DisconnectLink disconnect)
            => new ServerSender(socket, Sym.Encrypt, Sym.Decrypt, disconnect, logger);

        protected override async Task OnInitializeAsync(CancellationToken ct)
        {
            await TunnelSocket.ConnectAsync(
                new IPEndPoint(IPAddress.Parse(_serverAddress), ProtocolConstants.TunnelPort), ct);
            logger.Log(this, "мост создан");

            await ExchangeKeysAsync();

            await _parser.InitializeAsync(ct);
            Sym.SetReadyToEncrypt();
            StartPumps();
        }

        private async Task ExchangeKeysAsync()
        {
            var serverPublicKey = await Link.SendRequest(
                Box.Pack(new Box(Asym.GetPublicKey(), Box.Type.FirstConfigurationKey)));
            if (serverPublicKey == null)
                throw new InvalidOperationException("сервер не ответил на первый шаг обмена ключами");

            Asym.ComputeSharedSecret(serverPublicKey);

            var ack = await Link.SendRequest(
                Box.Pack(new Box(Asym.EncryptData(Sym.ExportKey()), Box.Type.SecondConfigurationKey)));
            if (ack == null)
                throw new InvalidOperationException("сервер не ответил на второй шаг обмена ключами");
        }

        private async Task SendTargetAsync(IPEndPoint target)
        {
            if (target.AddressFamily != AddressFamily.InterNetwork)
                throw new NotSupportedException("протокол Target пока умеет только IPv4");

            byte[] payload = new byte[6];
            Buffer.BlockCopy(ToBinary.LittleEndian<UInt16>((UInt16)target.Port), 0, payload, 0, 2);
            Buffer.BlockCopy(target.Address.GetAddressBytes(), 0, payload, 2, 4);

            logger.Log(this, "отправлен таргет");
            await Link.SendSingle(Box.Pack(new Box(payload, Box.Type.Target)));
        }
    }
}
