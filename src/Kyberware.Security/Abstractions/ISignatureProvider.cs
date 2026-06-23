namespace Kyberware.Security.Abstractions;

/// <summary>
/// Pár kľúčov pre digitálny podpis. Kľúče sú kódované bajty (formát závisí od algoritmu).
/// </summary>
public sealed record SignatureKeyPair(byte[] PublicKey, byte[] PrivateKey);

/// <summary>
/// Crypto-agilný poskytovateľ digitálnych podpisov. Implementácie: klasické (ECDSA P-256)
/// a post-kvantové (ML-DSA-65). Viď ADR-0009.
/// </summary>
public interface ISignatureProvider
{
    /// <summary>Stabilný identifikátor algoritmu (napr. <c>ML-DSA-65</c>).</summary>
    string AlgorithmId { get; }

    /// <summary>Vygeneruje nový pár kľúčov.</summary>
    SignatureKeyPair GenerateKeyPair();

    /// <summary>Podpíše správu privátnym kľúčom.</summary>
    byte[] Sign(byte[] privateKey, byte[] message);

    /// <summary>Overí podpis správy verejným kľúčom.</summary>
    bool Verify(byte[] publicKey, byte[] message, byte[] signature);
}
