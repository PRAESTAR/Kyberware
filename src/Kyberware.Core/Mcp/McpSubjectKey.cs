using System.Security.Cryptography;
using System.Text;

namespace Kyberware.Core.Mcp;

/// <summary>
/// Pseudonymný kľúč subjektu pre baseline (fáza F3) — **hash** identifikátora klienta (napr. IP).
/// Používa sa len ako in-memory kľúč s krátkou TTL; nelogujeme ho a neukladáme natrvalo
/// (privacy by design, ADR-0011).
/// </summary>
public static class McpSubjectKey
{
    /// <summary>Skrátený hex SHA-256 hash vstupu, alebo <c>null</c> pre prázdny vstup.</summary>
    public static string? From(string? clientIdentifier)
    {
        if (string.IsNullOrEmpty(clientIdentifier))
        {
            return null;
        }

        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(clientIdentifier));
        return Convert.ToHexStringLower(hash)[..16];
    }
}
