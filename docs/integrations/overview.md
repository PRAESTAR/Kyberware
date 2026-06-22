# Integrácie — prehľad

Kyberware spája externé systémy. Integrácie majú dve strany:

1. **Inbound** — externý systém posiela dáta do `Kyberware.Api` (REST endpointy, webhooky).
2. **Outbound** — Kyberware volá externé API z Infrastructure vrstvy cez HTTP klientov.

## Princípy

- Každý integračný partner má **vlastný DTO kontrakt** v `Kyberware.Application/Integrations/<Partner>/`.
- HTTP klienti sa registrujú cez **`IHttpClientFactory`** s **Polly** retry/circuit breaker.
- Citlivé credential-y (API kľúče, tokeny) sú v `appsettings.Local.json` (dev) alebo cez **dotnet user-secrets** / **Windows DPAPI** (prod).
- Každá integrácia má **odolnostný profil** — retry policy, timeout, backoff.
- Všetky inbound a outbound správy sa **logujú do MongoDB** (raw payload + metadata).

## Mapa zodpovedností

```mermaid
flowchart LR
    subgraph In[Inbound integrácie]
        Webhook[POST /api/webhooks/...]
        ApiCall[POST /api/integrations/...]
    end

    subgraph Layer[Application]
        Handler[Command/Query handler]
    end

    subgraph Out[Outbound integrácie]
        SapClient[ISapClient]
        CrmClient[ICrmClient]
        EmailClient[IEmailClient]
    end

    subgraph Sinks
        Mongo[(integration_messages)]
        SQL[(integrations)]
    end

    Webhook --> Handler
    ApiCall --> Handler
    Handler --> SapClient
    Handler --> CrmClient
    Handler --> EmailClient
    Handler --> Mongo
    Handler --> SQL
```

## Aktuálne integrácie

Aktuálne projekt **neobsahuje žiadnu konkrétnu integráciu** — kostra je pripravená, prvé partneri pribudnú podľa roadmapy. Tabuľka pribudne sem:

| Partner | Smer | Status | Implementácia |
| --- | --- | --- | --- |
| _(prázdne)_ | | | |

## Zoznam dokumentov

- [Pridanie integrácie](adding-integration.md) — krokový postup pre novú integráciu.
- [HTTP klient](http-client.md) — vzor outbound klientov s Polly.
