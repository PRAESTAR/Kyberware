namespace Kyberware.Infrastructure.Persistence.Sql.Configurations;

/// <summary>
/// Spoločné konštanty pre deterministický seed (EF <c>HasData</c>). Hodnoty musia byť
/// kompilačné konštanty, preto je čas inštalácie pevný „baseline" dátum schémy v1.
/// </summary>
internal static class SeedData
{
    /// <summary>Baseline časová pečiatka seedu (UTC) — dátum vzniku schémy v1.</summary>
    public static readonly DateTimeOffset Timestamp = new(2026, 6, 24, 0, 0, 0, TimeSpan.Zero);
}
