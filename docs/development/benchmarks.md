# Performance benchmarky

**BenchmarkDotNet** micro-benchmarky pre **hot / bezpečnostne-citlivé cesty**. Dopĺňajú výkonový
základ ([ADR-0015](../architecture/decisions/0015-ef-core-performance-baseline.md)); **load testy
endpointov** prídu s prvými reálnymi biznis endpointmi
([ADR-0008](../architecture/decisions/0008-security-and-scalability-baseline.md)).

## Spustenie

```powershell
# všetky benchmarky (Release; trvá niekoľko minút)
dotnet run -c Release --project tests/Kyberware.Benchmarks

# filter skupiny + rýchly náhľad
dotnet run -c Release --project tests/Kyberware.Benchmarks -- --filter *Mcp* --job short
```

Benchmarky **nie sú** súčasťou `run-tests.ps1` (sú pomalé a stroj-špecifické) — púšťajú sa na vyžiadanie.

## Čo meriame

| Skupina | Čo | Prečo |
| --- | --- | --- |
| `McpBenchmarks` | rule engine evaluate (čistý / škodlivý signál) | per-request réžia MCP edge seamu |
| `McpHotPathBenchmarks` | pseudonymizácia IP, status sink (aj pod 64 vláknami), baseline zápis/čítanie | komponenty, ktoré bežia na **každom** requeste — alokácie a kontencia |
| `PasswordHasherBenchmarks` | Argon2id `Hash` / `Verify` | cena master-heslo loginu (control plane) |

`McpHotPathBenchmarks` má `[MemoryDiagnoser]` — pri miliónoch requestov je **alokácia na request**
rovnako dôležitá ako čas, a `Status_record_contended` odhalí zdieľaný zámok ako serializačný bod.

## Orientačné výsledky (stroj-špecifické)

- **MCP rule engine ≈ stovky nanosekúnd** na request → **zanedbateľné** voči HTTP réžii.
- **MCP hot path**: zápis/čítanie baseline ≈ **50 ns bez alokácie**, status sink ≈ **26 ns**,
  pseudonymizácia IP ≈ 0,5 µs / 56 B (jediná alokácia = výsledný kľúč). Porovnanie pred/po
  optimalizácii je v [Architektúra → MCP](../architecture/mcp.md#vykon-na-hot-pathe).
- **Argon2id ≈ desiatky ms** → **zámerne pomalé** (memory-hard, anti-brute-force); akceptovateľné pre
  zriedkavý break-glass login.

> Reálne čísla generuj na cieľovom stroji / CI — závisia od HW.

## Ďalej
- Endpoint **load testy** (priepustnosť, p99, súbeh) zavedieme s prvými reálnymi endpointmi (ADR-0008).
- Crypto KEM/podpis benchmarky (klasické vs PQC) vieme doplniť do `Kyberware.Benchmarks`.
