using System;
using System.Threading.Tasks;
using JabrAPI;

namespace Nothing.Cryptography
{
    internal class SymCryptoDevice()
    {
        private readonly JabrAPI.RE5.ReKey _key = new();
        private bool _isKeySet = false;

        public byte[] ExportKey() => _key.ExportAsBinary();
        public void ImportKey(byte[] key) => _key.ImportFromBinary(key);
        public void SetReadyToEncrypt() => _isKeySet = true;

        public async Task<byte[]> Encrypt(byte[] content) => _isKeySet ? [.. JabrAPI.RE5.EncryptData.WithValidationAndNoising([.. content], _key).result] : content;
        public async Task<byte[]> Decript(byte[] content) => _isKeySet ? [.. JabrAPI.RE5.DecryptData.WithValidationAndDeNoising([.. content], _key, true)] : content;
    }
}
