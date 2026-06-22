using System.Net.Http.Json;
using Kyberware.Shared.Configuration;

namespace Kyberware.Web.Client.Services;

/// <inheritdoc />
public sealed class ConfigurationClient : IConfigurationClient
{
    private readonly HttpClient _http;

    public ConfigurationClient(HttpClient http) => _http = http;

    public Task<ConfigurationViewDto?> GetAsync(CancellationToken cancellationToken = default) =>
        _http.GetFromJsonAsync<ConfigurationViewDto>("api/admin/configuration", cancellationToken);
}
