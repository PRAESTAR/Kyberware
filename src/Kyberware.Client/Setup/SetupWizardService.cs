using Kyberware.Client.Configuration;
using Kyberware.Shared.Results;

namespace Kyberware.Client.Setup;

/// <summary>
/// Validácia inštalačného wizarda (ADR-0019 bod 3): uvítanie → akceptácia licencie → adresa
/// API servera → dokončenie. Čisto validačná logika bez I/O — perzistenciu (zápis
/// <c>clientsettings.json</c> override) rieši hostiteľ (napr. <c>ClientOptionsLoader</c>).
/// </summary>
public static class SetupWizardService
{
    /// <summary>
    /// Overí vstupy z wizarda a poskladá <see cref="ClientOptions"/>. Adresa API servera musí
    /// byť absolútna HTTP(S) URL — on-prem server zákazníka, nie fixný SaaS endpoint.
    /// </summary>
    public static Result<ClientOptions> Validate(
        bool licenseAccepted,
        string? apiBaseUrl,
        string? authority,
        string? clientId,
        IReadOnlyList<string>? scopes)
    {
        if (!licenseAccepted)
        {
            return Result<ClientOptions>.Failure(
                AppError.Validation("Pred pokračovaním je potrebné akceptovať licenčné podmienky."));
        }

        if (string.IsNullOrWhiteSpace(apiBaseUrl) ||
            !Uri.TryCreate(apiBaseUrl, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            return Result<ClientOptions>.Failure(
                AppError.Validation("Adresa API servera musí byť platná absolútna HTTP(S) URL."));
        }

        if (string.IsNullOrWhiteSpace(authority))
        {
            return Result<ClientOptions>.Failure(
                AppError.Validation("Chýba Entra authority (napr. https://login.microsoftonline.com/<tenantId>)."));
        }

        if (string.IsNullOrWhiteSpace(clientId))
        {
            return Result<ClientOptions>.Failure(
                AppError.Validation("Chýba Application (client) ID registrácie natívneho klienta."));
        }

        var effectiveScopes = scopes is { Count: > 0 } ? scopes : [];

        var options = new ClientOptions(
            ApiBaseUrl: uri.ToString().TrimEnd('/'),
            Authentication: new ClientAuthenticationOptions(authority, clientId, effectiveScopes));

        return Result<ClientOptions>.Success(options);
    }
}
