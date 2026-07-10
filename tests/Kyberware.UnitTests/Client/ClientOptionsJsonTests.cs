using System.Text.Json;
using FluentAssertions;
using Kyberware.Client.Configuration;

namespace Kyberware.UnitTests.Client;

/// <summary>
/// JSON kontrakt <c>clientsettings.json</c> — nové voliteľné polia nesmú rozbiť existujúce
/// konfigurácie zapísané wizardom pred ich pridaním (ADR-0020: <c>UpdateFeedUrl</c>).
/// </summary>
public sealed class ClientOptionsJsonTests
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    [Fact]
    public void Stare_clientsettings_bez_UpdateFeedUrl_sa_nacitaju_bez_zmeny()
    {
        const string legacyJson = """
        {
          "apiBaseUrl": "https://api.example.local",
          "authentication": { "authority": "https://login.microsoftonline.com/t", "clientId": "c1", "scopes": ["s"] }
        }
        """;

        var options = JsonSerializer.Deserialize<ClientOptions>(legacyJson, JsonOptions);

        options.Should().NotBeNull();
        options!.ApiBaseUrl.Should().Be("https://api.example.local");
        options.IsConfigured.Should().BeTrue();
        options.UpdateFeedUrl.Should().BeNull("chýbajúce pole = auto-update vypnutý, žiadna chyba");
    }

    [Fact]
    public void UpdateFeedUrl_sa_nacita_aj_zapise()
    {
        var options = new ClientOptions(
            "https://api.example.local",
            new ClientAuthenticationOptions("https://login.microsoftonline.com/t", "c1", ["s"]),
            UpdateFeedUrl: "https://server.example.local/kyberware-klient/");

        var roundTripped = JsonSerializer.Deserialize<ClientOptions>(
            JsonSerializer.Serialize(options, JsonOptions), JsonOptions);

        roundTripped.Should().NotBeNull();
        roundTripped!.UpdateFeedUrl.Should().Be("https://server.example.local/kyberware-klient/");
    }
}
