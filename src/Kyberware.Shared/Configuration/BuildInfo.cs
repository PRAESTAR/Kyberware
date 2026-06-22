using System.Reflection;
using System.Text.Json;

namespace Kyberware.Shared.Configuration;

/// <summary>
/// Verzia a build aplikácie. Načítava sa raz (lazy) z <c>build-info.json</c>
/// generovaného pri builde; ak súbor chýba (napr. iný typ nasadenia), použije sa
/// <see cref="AssemblyInformationalVersionAttribute"/> ako fallback.
/// </summary>
public sealed record BuildInfo(string Version, string Commit, DateTimeOffset? BuiltUtc)
{
    private static readonly Lazy<BuildInfo> Lazy = new(Load);

    /// <summary>Aktuálny build (cache-ovaný).</summary>
    public static BuildInfo Current => Lazy.Value;

    private static BuildInfo Load()
    {
        try
        {
            var path = Path.Combine(AppContext.BaseDirectory, "build-info.json");
            if (File.Exists(path))
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(path));
                var root = doc.RootElement;

                var version = GetString(root, "version") ?? "0.0.0";
                var commit = GetString(root, "commit");
                DateTimeOffset? built = DateTimeOffset.TryParse(GetString(root, "builtUtc"), out var dt) ? dt : null;

                return new BuildInfo(
                    version,
                    string.IsNullOrWhiteSpace(commit) ? "unknown" : commit,
                    built);
            }
        }
        catch
        {
            // Poškodený / nečitateľný build-info.json — spadneme na fallback nižšie.
        }

        // Fallback: informational version z assembly (napr. "0.1.0+<sha>").
        var assembly = Assembly.GetEntryAssembly() ?? typeof(BuildInfo).Assembly;
        var info = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0";

        var plus = info.IndexOf('+');
        var version2 = plus >= 0 ? info[..plus] : info;
        var commit2 = plus >= 0 ? info[(plus + 1)..] : string.Empty;

        return new BuildInfo(version2, string.IsNullOrWhiteSpace(commit2) ? "unknown" : commit2, null);
    }

    private static string? GetString(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) ? value.GetString() : null;
}
