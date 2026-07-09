using System.Security.Cryptography;

namespace Kyberware.Desktop.Offline;

/// <summary>
/// Chráni šifrovací kľúč lokálnej cache cez Windows DPAPI (ADR-0019 bod 5 — "šifrovanie cez
/// Kyberware.Security alebo OS DPAPI"). Kľúč je viazaný na aktuálny Windows profil
/// (<see cref="DataProtectionScope.CurrentUser"/>) — na inom stroji/účte sa nedá rozšifrovať.
/// </summary>
internal static class DpapiKeyProtector
{
    private const int KeySizeBytes = 32;

    public static string GetOrCreateDataKey(string keyFilePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(keyFilePath);

        if (File.Exists(keyFilePath))
        {
            var protectedBytes = File.ReadAllBytes(keyFilePath);
            var unprotected = ProtectedData.Unprotect(protectedBytes, optionalEntropy: null, DataProtectionScope.CurrentUser);
            return Convert.ToBase64String(unprotected);
        }

        var key = RandomNumberGenerator.GetBytes(KeySizeBytes);
        var protectedKey = ProtectedData.Protect(key, optionalEntropy: null, DataProtectionScope.CurrentUser);

        var directory = Path.GetDirectoryName(keyFilePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllBytes(keyFilePath, protectedKey);
        return Convert.ToBase64String(key);
    }
}
