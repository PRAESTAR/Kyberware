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
    public static string GetVersion(Assembly clientAssembly)
    {
        ArgumentNullException.ThrowIfNull(clientAssembly);

        var informational = clientAssembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion;

        return string.IsNullOrWhiteSpace(informational) ? "0.0.0" : informational;
    }
}
