using System.Reflection;
using FluentAssertions;
using Kyberware.Api.Controllers;
using Microsoft.AspNetCore.Mvc;

namespace Kyberware.IntegrationTests.Api;

/// <summary>API verzovanie (ADR-0016) — verejné endpointy sú pod <c>/api/v1</c> kvôli mobilným klientom.</summary>
public sealed class ApiVersioningTests
{
    [Fact]
    public void Health_controller_je_verzovany_pod_v1()
    {
        var route = typeof(HealthController).GetCustomAttribute<RouteAttribute>();

        route.Should().NotBeNull();
        route!.Template.Should().Be("api/v1/[controller]", "verejné API je verzované pod /api/v1 (ADR-0016)");
    }
}
