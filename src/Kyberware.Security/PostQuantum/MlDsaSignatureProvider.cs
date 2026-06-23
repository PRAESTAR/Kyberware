using Kyberware.Security.Abstractions;
using Org.BouncyCastle.Crypto.Generators;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Crypto.Signers;
using Org.BouncyCastle.Security;

namespace Kyberware.Security.PostQuantum;

/// <summary>
/// Post-kvantový digitálny podpis ML-DSA-65 (FIPS 204) cez BouncyCastle. Pure-managed,
/// teda beží aj na Windows Serveri 2019.
/// </summary>
public sealed class MlDsaSignatureProvider : ISignatureProvider
{
    private static readonly MLDsaParameters Parameters = MLDsaParameters.ml_dsa_65;

    /// <inheritdoc />
    public string AlgorithmId => CryptoAlgorithms.MlDsa65;

    /// <inheritdoc />
    public SignatureKeyPair GenerateKeyPair()
    {
        var generator = new MLDsaKeyPairGenerator();
        generator.Init(new MLDsaKeyGenerationParameters(new SecureRandom(), Parameters));
        var keyPair = generator.GenerateKeyPair();
        var publicKey = (MLDsaPublicKeyParameters)keyPair.Public;
        var privateKey = (MLDsaPrivateKeyParameters)keyPair.Private;
        return new SignatureKeyPair(publicKey.GetEncoded(), privateKey.GetEncoded());
    }

    /// <inheritdoc />
    public byte[] Sign(byte[] privateKey, byte[] message)
    {
        ArgumentNullException.ThrowIfNull(privateKey);
        ArgumentNullException.ThrowIfNull(message);

        var key = MLDsaPrivateKeyParameters.FromEncoding(Parameters, privateKey);
        var signer = new MLDsaSigner(Parameters, deterministic: false);
        signer.Init(forSigning: true, key);
        signer.BlockUpdate(message, 0, message.Length);
        return signer.GenerateSignature();
    }

    /// <inheritdoc />
    public bool Verify(byte[] publicKey, byte[] message, byte[] signature)
    {
        ArgumentNullException.ThrowIfNull(publicKey);
        ArgumentNullException.ThrowIfNull(message);
        ArgumentNullException.ThrowIfNull(signature);

        var key = MLDsaPublicKeyParameters.FromEncoding(Parameters, publicKey);
        var signer = new MLDsaSigner(Parameters, deterministic: false);
        signer.Init(forSigning: false, key);
        signer.BlockUpdate(message, 0, message.Length);
        return signer.VerifySignature(signature);
    }
}
