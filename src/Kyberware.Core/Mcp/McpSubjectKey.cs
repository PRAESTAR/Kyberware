using System.Buffers;
using System.Security.Cryptography;
using System.Text;

namespace Kyberware.Core.Mcp;

/// <summary>
/// Pseudonymný kľúč subjektu pre baseline (fáza F3) — **hash** identifikátora klienta (napr. IP).
/// Používa sa len ako in-memory kľúč s krátkou TTL; nelogujeme ho a neukladáme natrvalo
/// (privacy by design, ADR-0011).
/// </summary>
/// <remarks>
/// Počíta sa na **každom** requeste, keď je MCP zapnuté, takže je napísaný bez medzialokácií:
/// UTF-8 aj hash idú do zásobníka a alokuje sa len výsledný 16-znakový reťazec. Výstup je zhodný
/// s naivným <c>Convert.ToHexStringLower(SHA256.HashData(...))[..16]</c> — 16 hex znakov je presne
/// prvých 8 bajtov hashu.
/// </remarks>
public static class McpSubjectKey
{
    /// <summary>Počet bajtov hashu v kľúči (8 B = 16 hex znakov).</summary>
    private const int PrefixBytes = 8;

    /// <summary>Nad túto veľkosť UTF-8 vstupu sa siahne po poolovanom poli (bežná IP je do 45 B).</summary>
    private const int StackBufferBytes = 128;

    /// <summary>Skrátený hex SHA-256 hash vstupu, alebo <c>null</c> pre prázdny vstup.</summary>
    public static string? From(string? clientIdentifier) =>
        string.IsNullOrEmpty(clientIdentifier) ? null : From(clientIdentifier.AsSpan());

    /// <summary>Skrátený hex SHA-256 hash vstupu. Prázdny vstup dá hash prázdneho reťazca.</summary>
    public static string From(ReadOnlySpan<char> clientIdentifier)
    {
        var maxBytes = Encoding.UTF8.GetMaxByteCount(clientIdentifier.Length);

        byte[]? rented = null;
        Span<byte> buffer = stackalloc byte[StackBufferBytes];
        if (maxBytes > StackBufferBytes)
        {
            rented = ArrayPool<byte>.Shared.Rent(maxBytes);
            buffer = rented;
        }

        try
        {
            var written = Encoding.UTF8.GetBytes(clientIdentifier, buffer);

            Span<byte> hash = stackalloc byte[SHA256.HashSizeInBytes];
            SHA256.HashData(buffer[..written], hash);

            return Convert.ToHexStringLower(hash[..PrefixBytes]);
        }
        finally
        {
            if (rented is not null)
            {
                ArrayPool<byte>.Shared.Return(rented);
            }
        }
    }
}
