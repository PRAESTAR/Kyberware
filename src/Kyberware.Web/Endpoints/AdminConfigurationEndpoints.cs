using Kyberware.Shared.Configuration;

namespace Kyberware.Web.Endpoints;

/// <summary>
/// Admin endpoint pre prehľad efektívnej konfigurácie aplikácie. Citlivé hodnoty sa **úplne
/// maskujú** (<see cref="SensitiveValueMasker"/>) a endpoint **vyžaduje prihlásenie**.
/// Mapuje sa iba keď je zapnutá auth alebo v Development (viď <c>Program.cs</c>).
/// </summary>
public static class AdminConfigurationEndpoints
{
    public static IEndpointRouteBuilder MapAdminConfigurationEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/configuration").WithTags("admin", "configuration");

        group.MapGet("/", (IConfiguration configuration, IHostEnvironment environment) =>
        {
            var root = (IConfigurationRoot)configuration;
            var entries = root.AsEnumerable()
                .Where(kvp => kvp.Value is not null)
                .OrderBy(kvp => kvp.Key, StringComparer.OrdinalIgnoreCase)
                .Select(kvp => new ConfigurationEntryDto(kvp.Key, SensitiveValueMasker.Mask(kvp.Key, kvp.Value!)))
                .ToList();

            var view = new ConfigurationViewDto(
                EnvironmentName: environment.EnvironmentName,
                ApplicationName: environment.ApplicationName,
                GeneratedAt: DateTimeOffset.UtcNow,
                Entries: entries);

            return Results.Ok(view);
        })
        .RequireAuthorization()
        .WithName("GetEffectiveConfiguration")
        .WithDescription("Vráti efektívnu konfiguráciu s úplne maskovanými citlivými hodnotami. Vyžaduje prihlásenie.");

        return app;
    }
}
