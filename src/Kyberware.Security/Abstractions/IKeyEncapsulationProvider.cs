namespace Kyberware.Security.Abstractions;

/// <summary>
/// Pár kľúčov pre mechanizmus zapuzdrenia kľúča (KEM). Kľúče sú kódované bajty
/// (formát závisí od algoritmu — napr. SPKI/PKCS8 pre RSA, raw FIPS 203 pre ML-KEM).
/// </summary>
public sealed record KemKeyPair(byte[] PublicKey, byte[] PrivateKey);

/// <summary>
/// Výsledok zapuzdrenia: <see cref="Ciphertext"/> sa pošle druhej strane,
/// <see cref="SharedSecret"/> ostáva lokálne (obe strany ho odvodia rovnako).
/// </summary>
public sealed record KemEncapsulation(byte[] Ciphertext, byte[] SharedSecret);

/// <summary>
/// Crypto-agilný mechanizmus zapuzdrenia kľúča (Key Encapsulation Mechanism).
/// Implementácie: klasické (RSA-OAEP), post-kvantové (ML-KEM-768) a hybridné.
/// Viď ADR-0009.
/// </summary>
public interface IKeyEncapsulationProvider
{
    /// <summary>Stabilný identifikátor algoritmu (napr. <c>ML-KEM-768</c>).</summary>
    string AlgorithmId { get; }

    /// <summary>Vygeneruje nový pár kľúčov.</summary>
    KemKeyPair GenerateKeyPair();

    /// <summary>Zapuzdrí čerstvý zdieľaný tajný kľúč voči verejnému kľúču príjemcu.</summary>
    KemEncapsulation Encapsulate(byte[] publicKey);

    /// <summary>Z ciphertextu a privátneho kľúča odvodí rovnaký zdieľaný tajný kľúč.</summary>
    byte[] Decapsulate(byte[] privateKey, byte[] ciphertext);
}
