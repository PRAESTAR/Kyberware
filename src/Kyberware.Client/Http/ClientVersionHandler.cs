namespace Kyberware.Client.Http;

/// <summary>
/// Pripája hlavičku <c>X-Client-Version</c> na každý request voči <c>Kyberware.Api</c>, aby
/// server vedel vynútiť <c>Client:MinSupportedVersion</c> (ADR-0019 bod 4).
/// </summary>
public sealed class ClientVersionHandler : DelegatingHandler
{
    private const string HeaderName = "X-Client-Version";

    private readonly string _clientVersion;

    public ClientVersionHandler(string clientVersion)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(clientVersion);
        _clientVersion = clientVersion;
    }

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!request.Headers.Contains(HeaderName))
        {
            request.Headers.Add(HeaderName, _clientVersion);
        }

        return base.SendAsync(request, cancellationToken);
    }
}
