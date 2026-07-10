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

    /// <summary>
    /// Načíta existujúci kľúč, alebo vytvorí nový. Ak je súbor s kľúčom **nečitateľný**
    /// (poškodený, skopírovaný z iného profilu/stroja, orezaný pri páde), kľúč sa **regeneruje**
    /// namiesto pádu appky pri štarte — cache je odvodené dáta (cache-aside), nie zdroj pravdy,
    /// takže jej strata znamená len jedno online načítanie navyše. Volajúci musí počítať s tým,
    /// že po regenerácii sa starý šifrovaný súbor cache už nedá otvoriť
    /// (<see cref="LiteDbOfflineCache"/> ho v takom prípade zahodí a založí nanovo).
    /// </summary>
    public static string GetOrCreateDataKey(string keyFilePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(keyFilePath);

        if (File.Exists(keyFilePath))
        {
            try
            {
                var protectedBytes = File.ReadAllBytes(keyFilePath);
                var unprotected = ProtectedData.Unprotect(protectedBytes, optionalEntropy: null, DataProtectionScope.CurrentUser);
                return Convert.ToBase64String(unprotected);
            }
            catch (CryptographicException)
            {
                // Poškodený kľúč alebo iný Windows profil — prepíšeme novým nižšie.
            }
            catch (IOException)
            {
                // Nečitateľný súbor (napr. orezaný pri neočakávanom vypnutí) — regenerujeme.
            }
        }

        return CreateAndPersistKey(keyFilePath);
    }

    private static string CreateAndPersistKey(string keyFilePath)
    {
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
