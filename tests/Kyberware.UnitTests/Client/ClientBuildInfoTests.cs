using System.Reflection;
using FluentAssertions;
using Kyberware.Client;

namespace Kyberware.UnitTests.Client;

/// <summary>Vlastná SemVer verzia natívneho klienta, nezávislá od platformy (ADR-0019 bod 4).</summary>
public sealed class ClientBuildInfoTests
{
    [Fact]
    public void Cita_verziu_z_assembly_informational_version()
    {
        // Testovacie assembly (Kyberware.UnitTests) má vlastnú informational version z Directory.Build.props.
        var version = ClientBuildInfo.GetVersion(Assembly.GetExecutingAssembly());

        version.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public void Null_assembly_zlyha()
    {
        var act = () => ClientBuildInfo.GetVersion(null!);

        act.Should().Throw<ArgumentNullException>();
    }
}
