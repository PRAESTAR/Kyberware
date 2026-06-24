namespace Kyberware.Domain.System;

/// <summary>
/// Metadáta inštalácie systému — drží **verziu systému** a schémy. Singleton riadok (Id = 1),
/// vytvorený pri prvotnej inicializácii databázy.
/// </summary>
public sealed class SystemInfo
{
    /// <summary>Pevné Id singletonu (vždy 1).</summary>
    public int Id { get; set; }

    /// <summary>Verzia aplikácie (SemVer, napr. <c>1.0.0-alpha</c>).</summary>
    public string AppVersion { get; set; } = string.Empty;

    /// <summary>Verzia DB schémy (rastie s migráciami).</summary>
    public string SchemaVersion { get; set; } = string.Empty;

    /// <summary>Čas prvotnej inštalácie (UTC).</summary>
    public DateTimeOffset InstalledAtUtc { get; set; }

    /// <summary>Čas poslednej aktualizácie záznamu (UTC).</summary>
    public DateTimeOffset? UpdatedAtUtc { get; set; }
}
