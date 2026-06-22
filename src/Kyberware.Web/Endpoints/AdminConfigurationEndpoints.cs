using System.Text.RegularExpressions;
using Kyberware.Shared.Configuration;

namespace Kyberware.Web.Endpoints;

/// <summary>
/// Admin endpointy pre prehľad efektívnej konfigurácie aplikácie.
/// Citlivé hodnoty (heslá, kľúče) sa maskujú pred odoslaním klientovi.
/// </summary>
public static class AdminConfigurationEndpoints
{
    private static readonly string[] SensitiveKeyHints =
    {
        "password",
        "pwd",
        "secret",
        "apikey",
        "api_key",
        "token",
        "connectionstring",
        "connection-string",
    };

    public static IEndpointRouteBuilder MapAdminConfigurationEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/configuration").WithTags("admin", "configuration");

        group.MapGet("/", (IConfiguration configuration, IHostEnvironment environment) =>
        {
            var root = (IConfigurationRoot)configuration;
            var entries = root.AsEnumerable()
                .Where(kvp => kvp.Value is not null)
                .OrderBy(kvp => kvp.Key, StringComparer.OrdinalIgnoreCase)
                .Select(kvp => new ConfigurationEntryDto(kvp.Key, MaskIfSensitive(kvp.Key, kvp.Value!)))
                .ToList();

            var view = new ConfigurationViewDto(
                EnvironmentName: environment.EnvironmentName,
                ApplicationName: environment.ApplicationName,
                GeneratedAt: DateTimeOffset.UtcNow,
                Entries: entries);

            return Results.Ok(view);
        })
        .WithName("GetEffectiveConfiguration")
        .WithDescription("Vráti efektívnu konfiguráciu aplikácie s maskovanými citlivými hodnotami.");

        return app;
    }

    private static string MaskIfSensitive(string key, string value)
    {
        var loweredKey = key.ToLowerInvariant();
        if (SensitiveKeyHints.Any(hint => loweredKey.Contains(hint, StringComparison.Ordinal)))
        {
            return MaskValue(value);
        }

        return Regex.Replace(
            value,
            @"(?i)(password|pwd)\s*=\s*[^;]+",
            "$1=***",
            RegexOptions.CultureInvariant);
    }

    private static string MaskValue(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return value;
        }

        return value.Length <= 4 ? "***" : $"{value[..2]}***{value[^2..]}";
    }
}
