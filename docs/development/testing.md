# Testovanie

!!! danger "Povinné pravidlo (Definition of Done)"
    **Každý** nový modul, funkcionalita alebo oprava **musí** mať unit testy a **všetky**
    unit testy musia zbehnúť **bez erroru** (max. *warning* pri kompilácii — pozri
    [`TreatWarningsAsErrors`](conventions.md#treatwarningsaserrors)). Funkcionalita bez
    testov je **neúplná** a nesmie sa mergovať.

    Pred každým commitom/mergeom spusti **[`scripts/run-tests.ps1`](#test-log)**,
    ktorý skompiluje riešenie, spustí testy a vygeneruje **log** s kompilovanou verziou,
    dátumom a výsledkom každého testu (PASS / WARNING / ERROR + chybová hláška). Merguje sa
    len so „zeleným" logom (`OVERALL: OK`).

Projekt používa dve úrovne testov:

## Unit testy — `tests/Kyberware.UnitTests`

Rýchle, deterministické, bez I/O. Cieľ je pokryť:

- doménové invarianty (`Integration.Create` zlyhá pri prázdnom názve),
- handler logiku (s nahradenými dependencies cez NSubstitute),
- validátory (FluentValidation rules).

### Nástroje

- **xUnit** — testovací framework.
- **FluentAssertions** — čitateľné asserciie.
- **NSubstitute** — mock-y dependencies.

### Vzor

```csharp title="tests/Kyberware.UnitTests/Integrations/CreateIntegrationCommandHandlerTests.cs"
public class CreateIntegrationCommandHandlerTests
{
    [Fact]
    public async Task Execute_WithInvalidUrl_ReturnsValidationError()
    {
        // Arrange
        var repo = Substitute.For<IRepository<Integration>>();
        var validator = new CreateIntegrationCommandValidator();
        var handler = new CreateIntegrationCommandHandler(repo, validator);

        var cmd = new CreateIntegrationCommand("SAP", "not-a-url");

        // Act
        var result = await handler.ExecuteAsync(cmd, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Kind.Should().Be(AppErrorKind.Validation);
        await repo.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
    }
}
```

### Spustenie

```powershell
dotnet test tests/Kyberware.UnitTests/Kyberware.UnitTests.csproj
```

## Audit (security) testy — `tests/Kyberware.IntegrationTests/Security`

Podľa [ADR-0008](../architecture/decisions/0008-security-and-scalability-baseline.md)
vynucujeme bezpečnostné invarianty automatizovanými testami. Bežia cez in-memory
`TestServer` (bez Dockeru, bez bootovania celej app) nad zdieľaným hardeningom
z `Kyberware.Hosting`:

- prítomnosť povinných **security headers** (`X-Content-Type-Options`, `X-Frame-Options`,
  `Content-Security-Policy`, `Referrer-Policy`, `Permissions-Policy`),
- **rate limiter** vráti `429` po prekročení limitu,
- (po zapnutí auth) chránený endpoint bez tokenu → `401/403`.

Okrem testov beží v `scripts/run-tests.ps1` aj **dependency audit**
(`dotnet list package --vulnerable`) — jeho výsledok je v test-logu a nález zhodí beh.

## Integration testy — `tests/Kyberware.IntegrationTests`

Pomalšie, so skutočnými závislosťami (databáza, HTTP server). Pokrývajú:

- end-to-end request cez API (`WebApplicationFactory<Program>`),
- EF migrácie a repozitárne operácie (cez **Testcontainers**),
- MongoDB persistenciu (cez **Testcontainers.MongoDb**).

### Predpoklady

- **Docker Desktop** alebo **Podman** beží lokálne (Testcontainers spustí ephemeral kontajnery).

### Vzor

```csharp title="tests/Kyberware.IntegrationTests/Api/HealthEndpointTests.cs"
public class HealthEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public HealthEndpointTests(WebApplicationFactory<Program> factory) => _factory = factory;

    [Fact]
    public async Task GetHealth_ReturnsOk()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/v1/health");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadAsStringAsync();
        body.Should().Contain("\"status\":\"ok\"");
    }
}
```

### Vzor s Testcontainers (MS SQL)

```csharp
public class IntegrationRepositoryTests : IAsyncLifetime
{
    private readonly MsSqlContainer _sql = new MsSqlBuilder()
        .WithImage("mcr.microsoft.com/mssql/server:2022-latest")
        .WithPassword("Strong!Test#1")
        .Build();

    public async Task InitializeAsync()
    {
        await _sql.StartAsync();
        // migrácie
    }

    public Task DisposeAsync() => _sql.DisposeAsync().AsTask();

    [Fact]
    public async Task AddAndGet_RoundTrip_Succeeds()
    {
        var options = new DbContextOptionsBuilder<KyberwareDbContext>()
            .UseSqlServer(_sql.GetConnectionString())
            .Options;

        await using var ctx = new KyberwareDbContext(options);
        await ctx.Database.MigrateAsync();

        var repo = new EfRepository<Integration>(ctx);
        var integration = Integration.Create("SAP", "https://sap.example.com");

        await repo.AddAsync(integration, default);
        await ctx.SaveChangesAsync();

        var loaded = await repo.GetByIdAsync(integration.Id, default);
        loaded.Should().NotBeNull();
    }
}
```

### Spustenie

```powershell
dotnet test tests/Kyberware.IntegrationTests/Kyberware.IntegrationTests.csproj
```

## Test log (povinný pred mergeom) { #test-log }

Skript [`scripts/run-tests.ps1`](https://github.com/PRAESTAR/Kyberware/blob/develop/scripts/run-tests.ps1)
je referenčný spôsob ako overiť „Definition of Done" a zároveň vyprodukovať auditovateľný log.

```powershell
# celé riešenie (unit + integration; integration vyžaduje Docker)
pwsh ./scripts/run-tests.ps1

# len unit testy (bez Dockeru), Release konfigurácia
pwsh ./scripts/run-tests.ps1 -UnitOnly -Configuration Release
```

Čo skript urobí:

1. zistí **kompilovanú verziu** (`Directory.Build.props` → `<Version>`), git **commit** a **branch**,
2. spustí `dotnet build` a zaznamená počet **warningov** (a ich výpis, ak nejaké sú),
3. spustí `dotnet test` s **TRX** loggerom a rozparsuje výsledok každého testu,
4. zapíše čitateľný log do `artifacts/test-logs/` (git-ignored) + kópiu `latest.log`,
5. skončí s **exit kódom 0** len ak build prešiel a **žiadny** test nie je ERROR (inak 1 —
   vhodné do CI / pre-commit hooku).

Každý test je v logu označený ako **PASS**, **WARNING** (skipped — aj s dôvodom) alebo
**ERROR** (s chybovou hláškou). Príklad logu:

```text title="artifacts/test-logs/latest.log"
================================================================
 Kyberware - test log
================================================================
Version (compiled): 1.0.0
Git commit        : dd06792
Git branch        : devel
Date / time       : 2026-06-21 21:14:14 +02:00
Configuration     : Debug
Target            : tests/Kyberware.UnitTests/Kyberware.UnitTests.csproj

---------------- BUILD ----------------
Build: OK  (warnings: 0)

---------------- TESTS ----------------
Total: 4   PASS: 2   WARNING(skip): 1   ERROR: 1

[PASS   ] Kyberware.UnitTests.SmokeTests.Result_Success_IsSuccess
[ERROR  ] Kyberware.UnitTests.TempLogProbe.This_Fails_OnPurpose
          message: Expected actual to be 5 ..., but found 4.
          at: at FluentAssertions.Execution.XUnit2TestFramework.Throw(String message)
[WARNING] Kyberware.UnitTests.TempLogProbe.This_Is_Skipped
          skip: úmyselne preskočené na overenie WARNING vetvy

---------------- RESULT ----------------
OVERALL: FAILURE
```

!!! warning "Pred spustením zavri bežiacu appku"
    Skript buildí **celé riešenie**, takže bežiaci `Kyberware.Api` alebo `Kyberware.Desktop`
    drží zamknuté výstupné súbory a build padne na `MSB3027` / `MSB3021`
    („file is locked by…"). Nie je to chyba kódu — zavri appku a spusti znova:

    ```powershell
    Get-Process -Name 'Kyberware.Desktop','Kyberware.Api' -ErrorAction SilentlyContinue | Stop-Process -Force
    ```

!!! note "Poznámka k Windows PowerShell"
    Skript je úmyselne písaný v **ASCII** (zdroj) a TRX/`.props` číta cez `XmlDocument.Load()`,
    aby fungoval rovnako pod Windows PowerShell 5.1 aj PowerShell 7 a aby diakritika
    v hláškach testov ostala v logu korektná (UTF-8).

## Coverage

Coverlet collector je registrovaný v test projektoch. Generovanie reportu:

```powershell
dotnet test --collect:"XPlat Code Coverage"
# výstup: TestResults/<guid>/coverage.cobertura.xml

# voliteľne reportgenerator
dotnet tool install -g dotnet-reportgenerator-globaltool
reportgenerator -reports:TestResults/**/coverage.cobertura.xml -targetdir:coveragereport -reporttypes:HtmlInline_AzurePipelines
```

## CI testy

V `.github/workflows/build.yml` sa testy spúšťajú po builde. **Integration testy** vyžadujú Docker — runner musí byť `windows-2022` s pripraveným Docker Desktop alebo Linux runner.

## Pravidlá pre testy

1. **Povinné pokrytie** — každý nový modul / funkcionalita / oprava má unit testy
   (žiadny PR bez testov pre nový kód).
2. **Zelený log pred mergeom** — `scripts/run-tests.ps1` musí skončiť `OVERALL: OK`
   (build bez erroru, žiadny ERROR test; max. compile *warning*).
3. **Nezávislé** — žiaden test nesmie závisieť od poradia / iných testov.
4. **Deterministické** — žiadne `DateTime.Now` priamo, použi `IDateTimeProvider`.
5. **Fast unit, slow integration** — unit testy < 100 ms každý.
6. **Pokryjú happy path aj edge cases** (validácia, error handling).
7. **Žiadne magic stringy** v assertions — nahraď `Should().Be(SomeConstant)`.
