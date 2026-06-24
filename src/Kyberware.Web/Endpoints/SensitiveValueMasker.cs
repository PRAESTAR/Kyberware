using System.Text.RegularExpressions;

namespace Kyberware.Web.Endpoints;

/// <summary>
/// Maskovanie citlivých konfiguračných hodnôt pred odoslaním klientovi (admin config view).
/// **Úplná redakcia** — nikdy neodhaľuje časti tajomstva (žiadne prvé/posledné znaky).
/// </summary>
public static partial class SensitiveValueMasker
{
    private const string Redacted = "***";

    private static readonly string[] SensitiveKeyHints =
    {
        "password", "pwd", "secret", "clientsecret", "apikey", "api_key",
        "token", "credential", "privatekey", "private-key",
        "connectionstring", "connection-string",
    };

    /// <summary>
    /// Vráti hodnotu úplne maskovanú (<c>***</c>) ak kľúč vyzerá citlivo; inak zamaskuje
    /// aspoň inline tajomstvá v hodnote (napr. <c>Password=...</c>).
    /// </summary>
    public static string Mask(string key, string value)
    {
        ArgumentNullException.ThrowIfNull(key);

        if (string.IsNullOrEmpty(value))
        {
            return value;
        }

        var loweredKey = key.ToLowerInvariant();
        if (SensitiveKeyHints.Any(hint => loweredKey.Contains(hint, StringComparison.Ordinal)))
        {
            return Redacted;
        }

        // Inline tajomstvo v ne-citlivom kľúči (napr. connection string vo voľnom texte).
        return InlineSecretRegex().Replace(value, "$1=***");
    }

    [GeneratedRegex(@"(?i)(password|pwd|secret|token)\s*=\s*[^;]+", RegexOptions.CultureInvariant)]
    private static partial Regex InlineSecretRegex();
}
