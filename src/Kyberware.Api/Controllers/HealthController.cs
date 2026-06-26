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
    /// Vráti aktuálny stav API a verziu.
    /// </summary>
    [HttpGet]
    public IActionResult Get() => Ok(new
    {
        status = "ok",
        service = "Kyberware.Api",
        version = typeof(HealthController).Assembly.GetName().Version?.ToString() ?? "0.0.0",
        utcNow = DateTimeOffset.UtcNow,
    });
}
