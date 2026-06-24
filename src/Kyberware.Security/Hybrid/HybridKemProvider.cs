using System.Buffers.Binary;
using System.Security.Cryptography;
using Kyberware.Security.Abstractions;
using Kyberware.Security.Classical;
using Kyberware.Security.PostQuantum;

namespace Kyberware.Security.Hybrid;

/// <summary>
/// Hybridný KEM: klasický RSA-OAEP-3072 + post-kvantový ML-KEM-768. Zdieľaný tajný kľúč
/// je odvodený z OBOCH cez HKDF-SHA256, takže ostáva bezpečný, kým je neprelomený aspoň
/// jeden z algoritmov (odporúčaný migračný prístup — viď ADR-0009).
/// </summary>
public sealed class HybridKemProvider : IKeyEncapsulationProvider
{
    private const int SharedSecretBytes = 32;
    private static readonly byte[] HkdfInfo = "Kyberware/Hybrid-KEM/v1"u8.ToArray();

    private readonly RsaOaepKemProvider _classical;
    private readonly MlKemKemProvider _postQuantum;

    /// <summary>Vytvorí hybridný provider nad klasickým a post-kvantovým KEM-om.</summary>
    public HybridKemProvider(RsaOaepKemProvider classical, MlKemKemProvider postQuantum)
    {
        ArgumentNullException.ThrowIfNull(classical);
        ArgumentNullException.ThrowIfNull(postQuantum);
        _classical = classical;
        _postQuantum = postQuantum;
    }

    /// <inheritdoc />
    public string AlgorithmId => CryptoAlgorithms.HybridKem;

    /// <inheritdoc />
    public KemKeyPair GenerateKeyPair()
    {
        var classical = _classical.GenerateKeyPair();
        var pq = _postQuantum.GenerateKeyPair();
        return new KemKeyPair(
            Join(classical.PublicKey, pq.PublicKey),
            Join(classical.PrivateKey, pq.PrivateKey));
    }

    /// <inheritdoc />
    public KemEncapsulation Encapsulate(byte[] publicKey)
    {
        ArgumentNullException.ThrowIfNull(publicKey);

        var (classicalPub, pqPub) = Split(publicKey);
        var classical = _classical.Encapsulate(classicalPub);
        var pq = _postQuantum.Encapsulate(pqPub);

        var sharedSecret = Combine(classical.SharedSecret, pq.SharedSecret);
        return new KemEncapsulation(Join(classical.Ciphertext, pq.Ciphertext), sharedSecret);
    }

    /// <inheritdoc />
    public byte[] Decapsulate(byte[] privateKey, byte[] ciphertext)
    {
        ArgumentNullException.ThrowIfNull(privateKey);
        ArgumentNullException.ThrowIfNull(ciphertext);

        var (classicalPriv, pqPriv) = Split(privateKey);
        var (classicalCt, pqCt) = Split(ciphertext);

        var classicalSecret = _classical.Decapsulate(classicalPriv, classicalCt);
        var pqSecret = _postQuantum.Decapsulate(pqPriv, pqCt);
        return Combine(classicalSecret, pqSecret);
    }

    private static byte[] Combine(byte[] classicalSecret, byte[] postQuantumSecret)
    {
        var ikm = Join(classicalSecret, postQuantumSecret);
        return HKDF.DeriveKey(HashAlgorithmName.SHA256, ikm, SharedSecretBytes, salt: null, info: HkdfInfo);
    }

    // Length-prefixed (4 B big-endian) zreťazenie dvoch blobov.
    private static byte[] Join(byte[] first, byte[] second)
    {
        var result = new byte[8 + first.Length + second.Length];
        BinaryPrimitives.WriteInt32BigEndian(result.AsSpan(0), first.Length);
        first.CopyTo(result.AsSpan(4));
        BinaryPrimitives.WriteInt32BigEndian(result.AsSpan(4 + first.Length), second.Length);
        second.CopyTo(result.AsSpan(8 + first.Length));
        return result;
    }

    private static (byte[] First, byte[] Second) Split(byte[] blob)
    {
        if (blob.Length < 8)
        {
            throw new ArgumentException("Hybridný blob je príliš krátky.", nameof(blob));
        }

        var firstLength = BinaryPrimitives.ReadInt32BigEndian(blob.AsSpan(0));
        var secondOffset = 4 + firstLength;
        if (firstLength < 0 || secondOffset + 4 > blob.Length)
        {
            throw new ArgumentException("Hybridný blob má neplatnú dĺžku.", nameof(blob));
        }

        var first = blob.AsSpan(4, firstLength).ToArray();
        var secondLength = BinaryPrimitives.ReadInt32BigEndian(blob.AsSpan(secondOffset));
        if (secondLength < 0 || secondOffset + 4 + secondLength > blob.Length)
        {
            throw new ArgumentException("Hybridný blob má neplatnú dĺžku.", nameof(blob));
        }

        var second = blob.AsSpan(secondOffset + 4, secondLength).ToArray();
        return (first, second);
    }
}
