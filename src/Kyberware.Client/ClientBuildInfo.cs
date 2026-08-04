using System.Reflection;

namespace Kyberware.Client;

/// <summary>
/// Vlastná SemVer verzia natívneho klienta — nezávislá od platformy (ADR-0019 bod 4).
/// Číta sa z <see cref="AssemblyInformationalVersionAttribute"/> hostiteľského assembly.
/// </summary>
public static class ClientBuildInfo
{
    /// <summary>
    /// Vráti verziu klientského assembly (napr. <c>Kyberware.Desktop</c>), alebo <c>"0.0.0"</c>,
    /// ak assembly informačnú verziu nenesie.
    /// </summary>
    /// <remarks>
    /// Deterministický build pripája k informačnej verzii **build metadáta** (<c>+&lt;sha&gt;</c>).
    /// Tie sa tu odrezávajú: hodnota ide do hlavičky <c>X-Client-Version</c> a server ju parsuje
    /// ako číselné SemVer — s <c>+sha</c> by parsovanie zlyhalo a kompatibilitná kontrola
    /// (<c>Client:MinSupportedVersion</c>, ADR-0019 bod 4) by ticho neurobila nič. Rovnaký princíp
    /// má serverové <c>BuildInfo</c> v <c>Kyberware.Shared</c>. Pred-vydaniový suffix
    /// (<c>-rc.1</c>) sa **zachováva** — je súčasťou verzie.
    /// </remarks>
    public static string GetVersion(Assembly clientAssembly)
    {
        ArgumentNullException.ThrowIfNull(clientAssembly);

        var informational = clientAssembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion;

        if (string.IsNullOrWhiteSpace(informational))
        {
            return "0.0.0";
        }

        var plus = informational.IndexOf('+', StringComparison.Ordinal);
        return plus >= 0 ? informational[..plus] : informational;
    }
}
