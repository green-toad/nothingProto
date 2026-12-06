namespace Nothing.Common
{
    public static class ProtocolConstants
    {
        /// <summary>Порт, на котором сервер принимает туннельные соединения.</summary>
        public const int TunnelPort = 22233;

        /// <summary>Локальный SOCKS5-порт клиента.</summary>
        public const string LocalSocksAddress = "127.0.0.1";
        public const int LocalSocksPort = 8088;
    }
}
