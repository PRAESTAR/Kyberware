using FluentAssertions;
using Kyberware.Api.Endpoints;

namespace Kyberware.IntegrationTests.Security;

/// <summary>
/// Audit testy maskovania citlivých konfiguračných hodnôt (<see cref="SensitiveValueMasker"/>) —
/// admin config view nesmie odhaliť tajomstvá ani ich časti.
/// </summary>
public sealed class ConfigurationMaskingTests
{
    [Theory]
    [InlineData("Database:SqlServer:ConnectionString", "Server=.;Database=Kyberware;Password=hunter2;")]
    [InlineData("Authentication:MicrosoftEntra:ClientSecret", "super-secret-value-123")]
    [InlineData("Some:ApiKey", "AbCdEf123456")]
    [InlineData("Integration:Token", "tok_live_abcdef")]
    public void Sensitive_key_is_fully_redacted(string key, string value)
    {
        var masked = SensitiveValueMasker.Mask(key, value);

        masked.Should().Be("***", "citlivý kľúč sa maskuje úplne, bez odhalenia častí");
        masked.Should().NotContain(value[..3], "ani prvé znaky tajomstva nesmú uniknúť");
    }

    [Fact]
    public void Inline_secret_in_non_sensitive_key_is_masked()
    {
        var masked = SensitiveValueMasker.Mask("Some:FreeText", "Server=db;Password=hunter2;Other=ok");

        masked.Should().NotContain("hunter2");
        masked.Should().Contain("Other=ok", "ne-citlivé časti hodnoty ostanú");
    }

    [Fact]
    public void Non_sensitive_value_is_unchanged()
    {
        var masked = SensitiveValueMasker.Mask("Application:Name", "Kyberware");

        masked.Should().Be("Kyberware");
    }
}
