# Outbound HTTP klient — vzor

Pre outbound integrácie používame **`IHttpClientFactory`** s **Polly** pre resilience. Tento dokument je referenčný vzor.

## Registrácia v Infrastructure

```csharp title="Infrastructure/Integrations/Sap/SapModule.cs"
public static class SapModule
{
    public static IServiceCollection AddSapClient(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<SapClientOptions>(configuration.GetSection("Integrations:Sap"));

        services.AddHttpClient<ISapClient, SapClient>((sp, client) =>
        {
            var opts = sp.GetRequiredService<IOptions<SapClientOptions>>().Value;
            client.BaseAddress = new Uri(opts.BaseUrl);
            client.Timeout = TimeSpan.FromSeconds(opts.TimeoutSeconds);
            client.DefaultRequestHeaders.Add("X-Api-Key", opts.ApiKey);
        })
        .AddPolicyHandler(GetRetryPolicy())
        .AddPolicyHandler(GetCircuitBreakerPolicy());

        return services;
    }

    private static IAsyncPolicy<HttpResponseMessage> GetRetryPolicy() =>
        HttpPolicyExtensions
            .HandleTransientHttpError()
            .OrResult(r => r.StatusCode == HttpStatusCode.TooManyRequests)
            .WaitAndRetryAsync(
                retryCount: 3,
                sleepDurationProvider: attempt => TimeSpan.FromSeconds(Math.Pow(2, attempt)));

    private static IAsyncPolicy<HttpResponseMessage> GetCircuitBreakerPolicy() =>
        HttpPolicyExtensions
            .HandleTransientHttpError()
            .CircuitBreakerAsync(
                handledEventsAllowedBeforeBreaking: 5,
                durationOfBreak: TimeSpan.FromSeconds(30));
}
```

## Options

```csharp title="SapClientOptions.cs"
public sealed class SapClientOptions
{
    public string BaseUrl { get; init; } = string.Empty;
    public string ApiKey { get; init; } = string.Empty;
    public int TimeoutSeconds { get; init; } = 30;
    public int RetryCount { get; init; } = 3;
}
```

## Klient

```csharp title="SapClient.cs"
public interface ISapClient
{
    Task<Result<SapOrderDto>> GetOrderAsync(string orderId, CancellationToken ct);
}

public sealed class SapClient : ISapClient
{
    private readonly HttpClient _http;
    private readonly ILogger<SapClient> _logger;

    public SapClient(HttpClient http, ILogger<SapClient> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<Result<SapOrderDto>> GetOrderAsync(string orderId, CancellationToken ct)
    {
        try
        {
            var response = await _http.GetAsync($"orders/{orderId}", ct);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return Result<SapOrderDto>.Failure(AppError.NotFound($"Order '{orderId}' not found in SAP."));
            }
            response.EnsureSuccessStatusCode();
            var dto = await response.Content.ReadFromJsonAsync<SapOrderDto>(ct);
            return dto is not null
                ? Result<SapOrderDto>.Success(dto)
                : Result<SapOrderDto>.Failure(AppError.Unexpected("Empty response."));
        }
        catch (HttpRequestException ex) when (ex.StatusCode is null)
        {
            _logger.LogWarning(ex, "SAP outbound request failed (network).");
            return Result<SapOrderDto>.Failure(AppError.Unexpected("Sieťová chyba pri volaní SAP."));
        }
        catch (BrokenCircuitException)
        {
            _logger.LogWarning("SAP circuit breaker open.");
            return Result<SapOrderDto>.Failure(AppError.Unexpected("SAP integrácia je dočasne nedostupná."));
        }
    }
}
```

## Konfigurácia

`appsettings.json`:

```json
"Integrations": {
  "Sap": {
    "BaseUrl": "https://sap.partner.com/api",
    "ApiKey": "REPLACE",
    "TimeoutSeconds": 30,
    "RetryCount": 3
  }
}
```

## Pravidlá

1. **Timeout vždy** — `client.Timeout` musí byť explicitne nastavený (default 100s je príliš dlhý).
2. **Idempotentné GET-y** môžu retry-ovať voľne. **POST/PUT/DELETE** retry iba ak server označuje idempotenciu (napr. cez `Idempotency-Key`).
3. **Circuit breaker** vždy nad retry policy — chráni externý systém pred preťažením.
4. **`CancellationToken`** propagujeme do `_http.GetAsync(url, ct)`.
5. **Result pattern** — nikdy neházeme `HttpRequestException` cez Application vrstvu.
