using System.Security.Cryptography;
using Kyberware.Security.Abstractions;

namespace Kyberware.Security.Classical;

/// <summary>
/// Klasický podpis ECDSA na krivke P-256 s SHA-256. Beží na .NET BCL (Windows Server 2019).
/// </summary>
public sealed class EcdsaSignatureProvider : ISignatureProvider
{
    private static readonly HashAlgorithmName Hash = HashAlgorithmName.SHA256;

    /// <inheritdoc />
    public string AlgorithmId => CryptoAlgorithms.ClassicalSignature;

    /// <inheritdoc />
    public SignatureKeyPair GenerateKeyPair()
    {
        using var ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        return new SignatureKeyPair(ecdsa.ExportSubjectPublicKeyInfo(), ecdsa.ExportPkcs8PrivateKey());
    }

    /// <inheritdoc />
    public byte[] Sign(byte[] privateKey, byte[] message)
    {
        ArgumentNullException.ThrowIfNull(privateKey);
        ArgumentNullException.ThrowIfNull(message);

        using var ecdsa = ECDsa.Create();
        ecdsa.ImportPkcs8PrivateKey(privateKey, out _);
        return ecdsa.SignData(message, Hash);
    }

    /// <inheritdoc />
    public bool Verify(byte[] publicKey, byte[] message, byte[] signature)
    {
        ArgumentNullException.ThrowIfNull(publicKey);
        ArgumentNullException.ThrowIfNull(message);
        ArgumentNullException.ThrowIfNull(signature);

        using var ecdsa = ECDsa.Create();
        ecdsa.ImportSubjectPublicKeyInfo(publicKey, out _);
        return ecdsa.VerifyData(message, signature, Hash);
    }
}
