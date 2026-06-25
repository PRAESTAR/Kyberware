using FluentAssertions;
using Kyberware.Core.Mcp;

namespace Kyberware.UnitTests.Mcp;

/// <summary>Typové defaulty konfigurácie MCP (ADR-0014): bez configu je MCP vypnuté a fail-open.</summary>
public sealed class McpOptionsTests
{
    [Fact]
    public void Default_je_Off_a_fail_open()
    {
        var options = new McpOptions();

        options.Mode.Should().Be(McpMode.Off, "bez configu MCP nemá žiadny vplyv");
        options.FailMode.Should().Be(McpFailMode.Open);
    }
}
