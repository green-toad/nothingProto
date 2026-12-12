using System;
using System.Threading.Tasks;
using JabrAPI;
using JabrAPI.JabrTypes;

namespace Nothing.Cryptography
{
    internal class SymCryptoDevice()
    {
        private readonly JabrAPI.RE5.ReKey _key = new();
        private bool _isKeySet = false;

        internal DecryptLeftover _decryptLeftover = new();
        internal EncryptLeftover _encryptLeftover = new();



        public byte[] ExportKey() => _key.ExportAsBinary;
        public void ImportKey(byte[] key) => _key.ImportFromBinary(key);
        public void SetReadyToEncrypt() => _isKeySet = true;

        public async Task<byte[]> Encrypt(byte[] content) => _isKeySet ? RE5.EncryptData.SafeWithNoising(content, _key, ref _encryptLeftover).result : content;
        public async Task<byte[]> Decript(byte[] content) => _isKeySet ? RE5.DecryptData.SafeWithDeNoising(content, _key, ref _decryptLeftover, true).result : content;
    }
}
