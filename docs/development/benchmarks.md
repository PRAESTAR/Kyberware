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
| `PasswordHasherBenchmarks` | Argon2id `Hash` / `Verify` | cena master-heslo loginu (control plane) |

## Orientačné výsledky (stroj-špecifické)

- **MCP rule engine ≈ stovky nanosekúnd** na request → **zanedbateľné** voči HTTP réžii.
- **Argon2id ≈ desiatky ms** → **zámerne pomalé** (memory-hard, anti-brute-force); akceptovateľné pre
  zriedkavý break-glass login.

> Reálne čísla generuj na cieľovom stroji / CI — závisia od HW.

## Ďalej
- Endpoint **load testy** (priepustnosť, p99, súbeh) zavedieme s prvými reálnymi endpointmi (ADR-0008).
- Crypto KEM/podpis benchmarky (klasické vs PQC) vieme doplniť do `Kyberware.Benchmarks`.
