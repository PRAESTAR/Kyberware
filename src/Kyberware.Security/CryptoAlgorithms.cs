namespace Kyberware.Security;

/// <summary>
/// Stabilné identifikátory podporovaných algoritmov (viď ADR-0009). Tieto hodnoty sa
/// používajú v configu (<see cref="CryptoOptions"/>) aj ako <c>AlgorithmId</c> providerov.
/// </summary>
public static class CryptoAlgorithms
{
    // --- KEM (výmena / zapuzdrenie kľúča) ---

    /// <summary>Klasický KEM: RSA-3072 OAEP-SHA256.</summary>
    public const string ClassicalKem = "RSA-OAEP-3072";

    /// <summary>Post-kvantový KEM: ML-KEM-768 (FIPS 203).</summary>
    public const string MlKem768 = "ML-KEM-768";

    /// <summary>Hybrid: RSA-OAEP-3072 + ML-KEM-768 (bezpečné, kým ostane aspoň jeden neprelomený).</summary>
    public const string HybridKem = "Hybrid-RSA-OAEP-MLKEM768";

    // --- Digitálny podpis ---

    /// <summary>Klasický podpis: ECDSA P-256 (SHA-256).</summary>
    public const string ClassicalSignature = "ECDSA-P256";

    /// <summary>Post-kvantový podpis: ML-DSA-65 (FIPS 204).</summary>
    public const string MlDsa65 = "ML-DSA-65";
}
