using System.Net;

namespace Kyberware.UnitTests.Client;

/// <summary>Zachytí odchádzajúci <see cref="HttpRequestMessage"/> a vráti pripravenú odpoveď — bez reálneho HTTP.</summary>
internal sealed class StubHttpMessageHandler : HttpMessageHandler
{
    public HttpRequestMessage? CapturedRequest { get; private set; }

    private readonly HttpStatusCode _statusCode;
    private readonly HttpContent? _content;

    public StubHttpMessageHandler(HttpStatusCode statusCode = HttpStatusCode.OK, HttpContent? content = null)
    {
        _statusCode = statusCode;
        _content = content;
    }

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        CapturedRequest = request;
        var response = new HttpResponseMessage(_statusCode);
        if (_content is not null)
        {
            response.Content = _content;
        }

        return Task.FromResult(response);
    }
}
