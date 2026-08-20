using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Myya.Api.Configurations;
using Myya.Api.Services.Interfaces;

namespace Myya.Api.Services;

public sealed class EncryptionService : IEncryptionService
{
    private readonly byte[] _key;
    private readonly byte[] _iv;

    public EncryptionService(IOptions<EncryptionSettings> encryptionOptions)
    {
        var settings = encryptionOptions.Value;
        _key = Convert.FromBase64String(settings.AesKey);
        _iv = Convert.FromBase64String(settings.AesIv);

        if (_key.Length != 32)
            throw new InvalidOperationException("Encryption key must be 32 bytes for AES-256.");

        if (_iv.Length != 16)
            throw new InvalidOperationException("Encryption IV must be 16 bytes for AES.");
    }

    public string Encrypt(string plainText)
    {
        using var aes = Aes.Create();
        aes.Key = _key;
        aes.IV = _iv;
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;

        using var encryptor = aes.CreateEncryptor(aes.Key, aes.IV);
        var plainBytes = Encoding.UTF8.GetBytes(plainText);

        var encryptedBytes = encryptor.TransformFinalBlock(plainBytes, 0, plainBytes.Length);
        return Convert.ToBase64String(encryptedBytes);
    }

    public string Decrypt(string cipherText)
    {
        using var aes = Aes.Create();
        aes.Key = _key;
        aes.IV = _iv;
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;

        using var decryptor = aes.CreateDecryptor(aes.Key, aes.IV);
        var cipherBytes = Convert.FromBase64String(cipherText);
        var decryptedBytes = decryptor.TransformFinalBlock(cipherBytes, 0, cipherBytes.Length);
        return Encoding.UTF8.GetString(decryptedBytes);
    }
}
