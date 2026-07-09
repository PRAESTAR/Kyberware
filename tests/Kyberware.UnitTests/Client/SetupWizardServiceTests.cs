using FluentAssertions;
using Kyberware.Client.Setup;

namespace Kyberware.UnitTests.Client;

/// <summary>Validácia inštalačného wizarda — uvítanie → licencia → adresa API servera (ADR-0019 bod 3).</summary>
public sealed class SetupWizardServiceTests
{
    [Fact]
    public void Bez_akceptovania_licencie_zlyha()
    {
        var result = SetupWizardService.Validate(
            licenseAccepted: false,
            apiBaseUrl: "https://api.kyberware.example.local",
            authority: "https://login.microsoftonline.com/tenant",
            clientId: "client-id",
            scopes: ["api://kyberware-api/access_as_user"]);

        result.IsFailure.Should().BeTrue();
        result.Error!.Message.Should().Contain("licenč");
    }

    [Theory]
    [InlineData("")]
    [InlineData("nie-je-url")]
    [InlineData("ftp://api.kyberware.example.local")]
    public void Neplatna_adresa_api_servera_zlyha(string apiBaseUrl)
    {
        var result = SetupWizardService.Validate(
            licenseAccepted: true,
            apiBaseUrl: apiBaseUrl,
            authority: "https://login.microsoftonline.com/tenant",
            clientId: "client-id",
            scopes: []);

        result.IsFailure.Should().BeTrue();
    }

    [Fact]
    public void Chybajuca_authority_zlyha()
    {
        var result = SetupWizardService.Validate(
            licenseAccepted: true,
            apiBaseUrl: "https://api.kyberware.example.local",
            authority: string.Empty,
            clientId: "client-id",
            scopes: []);

        result.IsFailure.Should().BeTrue();
    }

    [Fact]
    public void Chybajuce_clientId_zlyha()
    {
        var result = SetupWizardService.Validate(
            licenseAccepted: true,
            apiBaseUrl: "https://api.kyberware.example.local",
            authority: "https://login.microsoftonline.com/tenant",
            clientId: string.Empty,
            scopes: []);

        result.IsFailure.Should().BeTrue();
    }

    [Fact]
    public void Platne_vstupy_poskladaju_client_options_bez_koncoveho_lomitka()
    {
        var result = SetupWizardService.Validate(
            licenseAccepted: true,
            apiBaseUrl: "https://api.kyberware.example.local/",
            authority: "https://login.microsoftonline.com/tenant",
            clientId: "client-id",
            scopes: ["api://kyberware-api/access_as_user"]);

        result.IsSuccess.Should().BeTrue();
        result.Value!.ApiBaseUrl.Should().Be("https://api.kyberware.example.local");
        result.Value.Authentication.ClientId.Should().Be("client-id");
        result.Value.IsConfigured.Should().BeTrue();
    }
}
