using FluentAssertions;
using Kyberware.Security;
using Kyberware.Security.Abstractions;
using Kyberware.Security.Classical;
using Kyberware.Security.Hybrid;
using Kyberware.Security.PostQuantum;
using Microsoft.Extensions.DependencyInjection;

namespace Kyberware.UnitTests.Security;

/// <summary>
/// Testy crypto-agilnej vrstvy (ADR-0009): KEM round-trip a podpisy pre klasické aj
/// post-kvantové algoritmy, hybrid, a výber providera podľa configu. Všetko pure-managed
/// (BouncyCastle) — beží aj na Windows Serveri 2019.
/// </summary>
public sealed class CryptoAgilityTests
{
    private static void AssertKemRoundtrip(IKeyEncapsulationProvider provider)
    {
        var keys = provider.GenerateKeyPair();

        var encapsulation = provider.Encapsulate(keys.PublicKey);
        var recovered = provider.Decapsulate(keys.PrivateKey, encapsulation.Ciphertext);

        encapsulation.SharedSecret.Should().NotBeEmpty();
        recovered.Should().Equal(encapsulation.SharedSecret, "obe strany musia odvodiť rovnaký tajný kľúč");
    }

    private static void AssertSignatureRoundtrip(ISignatureProvider provider)
    {
        var keys = provider.GenerateKeyPair();
        var message = "Kyberware post-quantum ready"u8.ToArray();

        var signature = provider.Sign(keys.PrivateKey, message);
        provider.Verify(keys.PublicKey, message, signature).Should().BeTrue();

        var tampered = "Kyberware post-quantum readZ"u8.ToArray();
        provider.Verify(keys.PublicKey, tampered, signature).Should().BeFalse("zmenená správa nesmie prejsť overením");
    }

    [Fact]
    public void RsaOaep_kem_roundtrip() => AssertKemRoundtrip(new RsaOaepKemProvider());

    [Fact]
    public void MlKem768_kem_roundtrip() => AssertKemRoundtrip(new MlKemKemProvider());

    [Fact]
    public void Hybrid_kem_roundtrip() =>
        AssertKemRoundtrip(new HybridKemProvider(new RsaOaepKemProvider(), new MlKemKemProvider()));

    [Fact]
    public void Ecdsa_sign_and_verify() => AssertSignatureRoundtrip(new EcdsaSignatureProvider());

    [Fact]
    public void MlDsa65_sign_and_verify() => AssertSignatureRoundtrip(new MlDsaSignatureProvider());

    [Fact]
    public void Di_selects_classical_by_default()
    {
        using var provider = new ServiceCollection().AddKyberwareCryptography().BuildServiceProvider();

        provider.GetRequiredService<IKeyEncapsulationProvider>().AlgorithmId.Should().Be(CryptoAlgorithms.ClassicalKem);
        provider.GetRequiredService<ISignatureProvider>().AlgorithmId.Should().Be(CryptoAlgorithms.ClassicalSignature);
    }

    [Fact]
    public void Di_selects_post_quantum_when_configured()
    {
        using var provider = new ServiceCollection()
            .AddKyberwareCryptography(o =>
            {
                o.Kem = CryptoMode.PostQuantum;
                o.Signature = CryptoMode.PostQuantum;
            })
            .BuildServiceProvider();

        provider.GetRequiredService<IKeyEncapsulationProvider>().AlgorithmId.Should().Be(CryptoAlgorithms.MlKem768);
        provider.GetRequiredService<ISignatureProvider>().AlgorithmId.Should().Be(CryptoAlgorithms.MlDsa65);
    }

    [Fact]
    public void Di_selects_hybrid_kem_when_configured()
    {
        using var provider = new ServiceCollection()
            .AddKyberwareCryptography(o => o.Kem = CryptoMode.Hybrid)
            .BuildServiceProvider();

        provider.GetRequiredService<IKeyEncapsulationProvider>().AlgorithmId.Should().Be(CryptoAlgorithms.HybridKem);
    }
}
