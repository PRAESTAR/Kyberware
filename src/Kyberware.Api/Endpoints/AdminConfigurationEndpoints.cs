using Kyberware.Shared.Configuration;

namespace Kyberware.Api.Endpoints;

/// <summary>
/// Admin endpoint pre prehľad efektívnej konfigurácie aplikácie. Citlivé hodnoty sa **úplne
/// maskujú** (<see cref="SensitiveValueMasker"/>). Prístup riadi hostiteľ na úrovni skupiny
/// (<c>Program.cs</c>): za loginom keď je auth zapnutá; v Development bez auth anonymne;
/// v produkcii bez auth sa nemapuje.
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
        .WithName("GetEffectiveConfiguration")
        .WithDescription("Vráti efektívnu konfiguráciu s úplne maskovanými citlivými hodnotami.");

        return app;
    }
}
