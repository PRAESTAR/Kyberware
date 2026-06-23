using System.Security.Cryptography;
using Kyberware.Security.Abstractions;

namespace Kyberware.Security.Classical;

/// <summary>
/// Klasický KEM postavený na RSA-3072 + OAEP-SHA256. Zapuzdrenie = vygenerovať náhodný
/// 256-bitový tajný kľúč a zašifrovať ho verejným kľúčom príjemcu. Beží na .NET BCL,
/// teda aj na Windows Serveri 2019.
/// </summary>
public sealed class RsaOaepKemProvider : IKeyEncapsulationProvider
{
    private const int KeySizeBits = 3072;
    private const int SharedSecretBytes = 32;
    private static readonly RSAEncryptionPadding Padding = RSAEncryptionPadding.OaepSHA256;

    /// <inheritdoc />
    public string AlgorithmId => CryptoAlgorithms.ClassicalKem;

    /// <inheritdoc />
    public KemKeyPair GenerateKeyPair()
    {
        using var rsa = RSA.Create(KeySizeBits);
        return new KemKeyPair(rsa.ExportSubjectPublicKeyInfo(), rsa.ExportPkcs8PrivateKey());
    }

    /// <inheritdoc />
    public KemEncapsulation Encapsulate(byte[] publicKey)
    {
        ArgumentNullException.ThrowIfNull(publicKey);

        var sharedSecret = RandomNumberGenerator.GetBytes(SharedSecretBytes);
        using var rsa = RSA.Create();
        rsa.ImportSubjectPublicKeyInfo(publicKey, out _);
        var ciphertext = rsa.Encrypt(sharedSecret, Padding);
        return new KemEncapsulation(ciphertext, sharedSecret);
    }

    /// <inheritdoc />
    public byte[] Decapsulate(byte[] privateKey, byte[] ciphertext)
    {
        ArgumentNullException.ThrowIfNull(privateKey);
        ArgumentNullException.ThrowIfNull(ciphertext);

        using var rsa = RSA.Create();
        rsa.ImportPkcs8PrivateKey(privateKey, out _);
        return rsa.Decrypt(ciphertext, Padding);
    }
}
