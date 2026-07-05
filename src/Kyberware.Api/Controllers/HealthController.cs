using Kyberware.Shared.Configuration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kyberware.Api.Controllers;

/// <summary>
/// Diagnostické endpointy pre overenie behu API. Vždy prístupné anonymne
/// (aj keď je zapnutá Entra autentifikácia) — slúžia ako warmup / liveness probe.
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
[AllowAnonymous]
public sealed class HealthController : ControllerBase
{
    /// <summary>
    /// Vráti aktuálny stav API a verziu (čisté SemVer z BuildInfo — assembly verzia je
    /// 4-miestna a stráca pred-vydaniové suffixy).
    /// </summary>
    [HttpGet]
    public IActionResult Get() => Ok(new
    {
        status = "ok",
        service = "Kyberware.Api",
        version = BuildInfo.Current.Version,
        utcNow = DateTimeOffset.UtcNow,
    });
}
