using FluentAssertions;
using Kyberware.Shared.Configuration;

namespace Kyberware.UnitTests.Configuration;

/// <summary>
/// Testy GA4 konfigurácie (ADR-0012). Kľúčový invariant: **privacy by default** — bez
/// explicitného zapnutia žiadny tracking.
/// </summary>
public sealed class AnalyticsOptionsTests
{
    [Fact]
    public void Ga4_is_disabled_by_default()
    {
        var options = new KyberwareOptions();

        options.Analytics.Ga4.Enabled.Should().BeFalse("GA4 nesmie trackovať bez explicitného zapnutia");
        options.Analytics.Ga4.MeasurementId.Should().BeEmpty();
    }
}
