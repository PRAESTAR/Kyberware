using Kyberware.Shared.Configuration;

namespace Kyberware.Web.Client.Services;

/// <summary>
/// Klient pre admin configuration endpoint na Kyberware.Web hostiteľovi.
/// </summary>
public interface IConfigurationClient
{
    Task<ConfigurationViewDto?> GetAsync(CancellationToken cancellationToken = default);
}
