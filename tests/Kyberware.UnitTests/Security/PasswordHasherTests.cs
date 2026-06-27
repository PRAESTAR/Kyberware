using FluentAssertions;
using Kyberware.Security.Passwords;

namespace Kyberware.UnitTests.Security;

/// <summary>Argon2id master-password hasher (control plane MCP, ADR-0014) — round-trip + odolnosť.</summary>
public sealed class PasswordHasherTests
{
    private static readonly IPasswordHasher Hasher = new Argon2idPasswordHasher();

    [Fact]
    public void Verify_spravne_heslo_prejde_nespravne_zlyha()
    {
        var verifier = Hasher.Hash("super-tajne-master-heslo");

        verifier.Should().StartWith("$argon2id$", "PHC formát");
        Hasher.Verify("super-tajne-master-heslo", verifier).Should().BeTrue();
        Hasher.Verify("zle-heslo", verifier).Should().BeFalse();
    }

    [Fact]
    public void Rovnake_heslo_ma_iny_verifier_kvoli_soli()
    {
        Hasher.Hash("x").Should().NotBe(Hasher.Hash("x"), "náhodná soľ → iný verifier");
    }

    [Fact]
    public void Prazdny_alebo_neplatny_verifier_zlyha()
    {
        Hasher.Verify("x", string.Empty).Should().BeFalse("prázdny verifier = control plane vypnutý");
        Hasher.Verify("x", "nezmysel").Should().BeFalse();
    }
}
