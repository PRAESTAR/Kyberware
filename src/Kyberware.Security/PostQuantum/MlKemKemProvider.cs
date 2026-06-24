using Kyberware.Security.Abstractions;
using Org.BouncyCastle.Crypto.Generators;
using Org.BouncyCastle.Crypto.Kems;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Security;

namespace Kyberware.Security.PostQuantum;

/// <summary>
/// Post-kvantový KEM ML-KEM-768 (FIPS 203) cez BouncyCastle. Implementácia je
/// pure-managed, takže nezávisí od OS a beží aj na Windows Serveri 2019.
/// </summary>
public sealed class MlKemKemProvider : IKeyEncapsulationProvider
{
    private static readonly MLKemParameters Parameters = MLKemParameters.ml_kem_768;

    /// <inheritdoc />
    public string AlgorithmId => CryptoAlgorithms.MlKem768;

    /// <inheritdoc />
    public KemKeyPair GenerateKeyPair()
    {
        var generator = new MLKemKeyPairGenerator();
        generator.Init(new MLKemKeyGenerationParameters(new SecureRandom(), Parameters));
        var keyPair = generator.GenerateKeyPair();
        var publicKey = (MLKemPublicKeyParameters)keyPair.Public;
        var privateKey = (MLKemPrivateKeyParameters)keyPair.Private;
        return new KemKeyPair(publicKey.GetEncoded(), privateKey.GetEncoded());
    }

    /// <inheritdoc />
    public KemEncapsulation Encapsulate(byte[] publicKey)
    {
        ArgumentNullException.ThrowIfNull(publicKey);

        var key = MLKemPublicKeyParameters.FromEncoding(Parameters, publicKey);
        var encapsulator = new MLKemEncapsulator(Parameters);
        encapsulator.Init(key);

        var ciphertext = new byte[encapsulator.EncapsulationLength];
        var sharedSecret = new byte[encapsulator.SecretLength];
        encapsulator.Encapsulate(ciphertext, 0, ciphertext.Length, sharedSecret, 0, sharedSecret.Length);
        return new KemEncapsulation(ciphertext, sharedSecret);
    }

    /// <inheritdoc />
    public byte[] Decapsulate(byte[] privateKey, byte[] ciphertext)
    {
        ArgumentNullException.ThrowIfNull(privateKey);
        ArgumentNullException.ThrowIfNull(ciphertext);

        var key = MLKemPrivateKeyParameters.FromEncoding(Parameters, privateKey);
        var decapsulator = new MLKemDecapsulator(Parameters);
        decapsulator.Init(key);

        var sharedSecret = new byte[decapsulator.SecretLength];
        decapsulator.Decapsulate(ciphertext, 0, ciphertext.Length, sharedSecret, 0, sharedSecret.Length);
        return sharedSecret;
    }
}
