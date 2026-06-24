namespace Kyberware.Security;

/// <summary>
/// Konfigurácia výberu krypto algoritmov (sekcia <c>Security:Crypto</c>). Crypto-agilita
/// podľa ADR-0009 — prepnutie na post-kvantové je zmena configu, nie kódu.
/// </summary>
/// <remarks>
/// Default je <b>klasické</b> kvôli kompatibilite (Windows Server 2019) a žiadnej zmene
/// správania. PQC providery sú pure-managed (BouncyCastle), takže bežia aj na Serveri 2019.
/// </remarks>
public sealed class CryptoOptions
{
    /// <summary>Názov sekcie v konfigurácii.</summary>
    public const string SectionName = "Security:Crypto";

    /// <summary>
    /// Vybraný KEM: <c>Classical</c> (default), <c>MLKem768</c> alebo <c>Hybrid</c>.
    /// </summary>
    public CryptoMode Kem { get; set; } = CryptoMode.Classical;

    /// <summary>
    /// Vybraný podpis: <c>Classical</c> (default) alebo <c>PostQuantum</c> (ML-DSA-65).
    /// </summary>
    public CryptoMode Signature { get; set; } = CryptoMode.Classical;
}

/// <summary>Režim výberu krypto primitíva.</summary>
public enum CryptoMode
{
    /// <summary>Klasický algoritmus (RSA / ECDSA).</summary>
    Classical = 0,

    /// <summary>Post-kvantový algoritmus (ML-KEM-768 / ML-DSA-65).</summary>
    PostQuantum = 1,

    /// <summary>Hybrid klasický + post-kvantový (platí len pre KEM).</summary>
    Hybrid = 2,
}
