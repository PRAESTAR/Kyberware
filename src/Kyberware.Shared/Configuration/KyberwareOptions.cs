namespace Kyberware.Shared.Configuration;

/// <summary>
/// Typovaný koreň celej aplikačnej konfigurácie (súbor <c>kyberware.json</c>).
/// Toto je jediný zdroj pravdy pre nastavenia, ktoré určujú správanie aplikácie.
/// Naviazaný z koreňa konfigurácie a overený pri štarte
/// (<see cref="KyberwareOptionsValidator"/>).
/// </summary>
public sealed class KyberwareOptions
{
    /// <summary>Sekcie sa viažu z koreňa konfigurácie — žiadny prefix.</summary>
    public ApplicationOptions Application { get; init; } = new();

    public DatabaseOptions Database { get; init; } = new();

    public ApiOptions Api { get; init; } = new();

    /// <summary>Sekcia <c>Analytics</c> — webová analytika (GA4), viď ADR-0012.</summary>
    public AnalyticsOptions Analytics { get; init; } = new();

    /// <summary>Feature flagy: kľúč → zapnuté/vypnuté.</summary>
    public Dictionary<string, bool> Features { get; init; } = new();
}

/// <summary>Sekcia <c>Analytics</c> — webová analytika.</summary>
public sealed class AnalyticsOptions
{
    public Ga4Options Ga4 { get; init; } = new();
}

/// <summary>
/// Sekcia <c>Analytics:Ga4</c> — Google Analytics 4 (ADR-0012). Config-driven, neskôr DB-driven.
/// Snippet sa injektuje za behu iba ak <see cref="Enabled"/> a používateľ dal **súhlas** (consent-gated).
/// </summary>
public sealed class Ga4Options
{
    /// <summary>Zapnutie GA4. **Default false** (privacy by default).</summary>
    public bool Enabled { get; init; }

    /// <summary>Measurement ID (formát <c>G-XXXXXXXXXX</c>). Nie je tajomstvo.</summary>
    public string MeasurementId { get; init; } = string.Empty;
}

/// <summary>Sekcia <c>Application</c>.</summary>
public sealed class ApplicationOptions
{
    public string Name { get; init; } = "Kyberware";
}

/// <summary>Sekcia <c>Database</c> — relačná aj dokumentová.</summary>
public sealed class DatabaseOptions
{
    public SqlServerOptions SqlServer { get; init; } = new();

    public MongoConnectionOptions Mongo { get; init; } = new();
}

/// <summary>Sekcia <c>Database:SqlServer</c>.</summary>
public sealed class SqlServerOptions
{
    public string ConnectionString { get; init; } = string.Empty;
}

/// <summary>Sekcia <c>Database:Mongo</c>.</summary>
public sealed class MongoConnectionOptions
{
    public string ConnectionString { get; init; } = string.Empty;

    public string Database { get; init; } = "Kyberware";
}

/// <summary>Sekcia <c>Api</c> — nastavenia pre verejné REST API.</summary>
public sealed class ApiOptions
{
    /// <summary>Voliteľná base URL verejného API (pre WASM klienta z iného hostu).</summary>
    public string BaseUrl { get; init; } = string.Empty;

    public CorsOptions Cors { get; init; } = new();
}

/// <summary>Sekcia <c>Api:Cors</c>.</summary>
public sealed class CorsOptions
{
    public string[] AllowedOrigins { get; init; } = [];
}
