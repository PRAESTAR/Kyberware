using System.Net;
using System.Net.Http.Json;
using Kyberware.Shared.Configuration;

namespace Kyberware.Client.Api;

/// <inheritdoc cref="IKyberwareApiClient"/>
public sealed class KyberwareApiClient : IKyberwareApiClient
{
    private readonly HttpClient _httpClient;

    public KyberwareApiClient(HttpClient httpClient)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        _httpClient = httpClient;
    }

    public async Task<bool> CheckHealthAsync(CancellationToken cancellationToken)
    {
        using var response = await _httpClient.GetAsync("/api/v1/health", cancellationToken).ConfigureAwait(false);
        return response.IsSuccessStatusCode;
    }

    public async Task<ApplicationInfoDto?> GetApplicationInfoAsync(CancellationToken cancellationToken)
    {
        using var response = await _httpClient
            .GetAsync("/api/v1/admin/info", cancellationToken)
            .ConfigureAwait(false);

        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content
            .ReadFromJsonAsync<ApplicationInfoDto>(cancellationToken)
            .ConfigureAwait(false);
    }
}
