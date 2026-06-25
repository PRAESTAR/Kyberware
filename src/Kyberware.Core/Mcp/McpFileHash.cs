using System.Security.Cryptography;

namespace Kyberware.Core.Mcp;

/// <summary>Hash kritického súboru pre integrity self-check (fáza F5). SHA-256, pure-managed.</summary>
public static class McpFileHash
{
    /// <summary>Vráti hex SHA-256 obsahu súboru, alebo <c>null</c> ak neexistuje/je nečitateľný.</summary>
    public static string? Compute(string path)
    {
        try
        {
            if (!File.Exists(path))
            {
                return null;
            }

            using var stream = File.OpenRead(path);
            return Convert.ToHexStringLower(SHA256.HashData(stream));
        }
        catch (IOException)
        {
            return null;
        }
    }
}
