# Pridanie novej integrácie — checklist

Tento dokument popisuje krokový postup pre pridanie novej integračnej koncovky do Kyberware.

## 1. Definuj scope a smer

- [ ] Inbound (partner posiela k nám) alebo outbound (my voláme partnera) alebo oboje?
- [ ] Aký kontrakt? OpenAPI, SOAP, custom JSON, webhook signatúra?
- [ ] Aké autentifikácia? API key v hlavičke, OAuth2 client credentials, mTLS?
- [ ] Aké error scenáre? Retry vs idempotencia.

Výsledok: krátky **integration brief** v `docs/integrations/<partner>.md`.

## 2. Vytvor feature adresár v Application

```text
src/Kyberware.Application/Integrations/<Partner>/
├── Commands/
├── Queries/
├── Validators/
├── Dto/
└── Abstractions/    # interfaces pre outbound klientov
```

## 3. Definuj DTO

Ak DTO putujú **do WASM klienta**, daj ich do `Kyberware.Shared/Integrations/<Partner>/`. Inak ostanú v Application/Dto.

## 4. Pre outbound: Implementuj klient v Infrastructure

```text
src/Kyberware.Infrastructure/Integrations/<Partner>/
├── <Partner>Client.cs            # implementácia I<Partner>Client
├── <Partner>ClientOptions.cs     # connection settings
└── <Partner>Module.cs            # AddPartner(IServiceCollection, IConfiguration)
```

Príklad: [HTTP klient](http-client.md).

## 5. Registruj v DI

```csharp title="Infrastructure/DependencyInjection.cs"
services.AddPartner(configuration); // extension method z PartnerModule
```

## 6. Pre inbound: Vytvor controller / minimal-API

V `Kyberware.Api`:

```csharp title="Controllers/Webhooks/<Partner>WebhookController.cs"
[ApiController]
[Route("api/webhooks/<partner>")]
public sealed class PartnerWebhookController : ControllerBase
{
    private readonly IReceivePartnerEventCommand _handler;

    public PartnerWebhookController(IReceivePartnerEventCommand handler) => _handler = handler;

    [HttpPost]
    public async Task<IActionResult> Receive(
        [FromBody] PartnerEventDto payload,
        [FromHeader(Name = "X-Partner-Signature")] string signature,
        CancellationToken ct)
    {
        var result = await _handler.ExecuteAsync(payload, signature, ct);
        return result.IsSuccess ? Accepted() : BadRequest(result.Error);
    }
}
```

## 7. Konfigurácia v `appsettings.json`

```json
"Integrations": {
  "Partner": {
    "BaseUrl": "https://api.partner.com",
    "ApiKey": "REPLACE_IN_LOCAL_OR_SECRETS",
    "TimeoutSeconds": 30,
    "RetryCount": 3
  }
}
```

Citlivé hodnoty doplníme cez `appsettings.Local.json` alebo `dotnet user-secrets`.

## 8. Logovanie a monitoring

- [ ] Inbound: zalogovať raw payload do MongoDB (`integration_messages`).
- [ ] Outbound: log `Information` pri request/response, `Warning` pri retry, `Error` pri zlyhaní circuit breaker.
- [ ] Metriky (neskôr): počet úspešných/neúspešných volaní, latencia.

## 9. Testy

- [ ] **Unit tests** v `Kyberware.UnitTests/Integrations/<Partner>` — handler logika, validácia signatúr.
- [ ] **Integration tests** v `Kyberware.IntegrationTests/Integrations/<Partner>` — end-to-end cez `WebApplicationFactory`, prípadne **WireMock.Net** pre simuláciu externého API.

## 10. Dokumentácia

- [ ] Vytvor `docs/integrations/<partner>.md` s briefingom, kontraktom, troubleshooting tipmi.
- [ ] Pridaj do tabuľky integrácií v [`overview.md`](overview.md).
- [ ] Ak rozhodnutie je netriviálne (auth model, error semantics), zachyti v ADR.

## Checklist pred merge do `develop`

- [ ] Všetky testy prechádzajú (`dotnet test`)
- [ ] Build čistý (`dotnet build` — 0 warnings, 0 errors)
- [ ] Žiadne credential-y v repo
- [ ] Aktualizovaný `docs/integrations/<partner>.md`
- [ ] Aktualizované `appsettings.json` (s placeholder hodnotami)
