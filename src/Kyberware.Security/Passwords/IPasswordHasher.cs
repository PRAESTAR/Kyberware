namespace Kyberware.Security.Passwords;

/// <summary>
/// Hashovanie a overovanie hesiel (memory-hard KDF). Používa sa pre **master heslo** ovládania MCP
/// (ADR-0014) — ukladá sa len **sealed verifier**, nikdy plaintext.
/// </summary>
public interface IPasswordHasher
{
    /// <summary>Vytvorí verifier (PHC reťazec) z hesla — na vygenerovanie hodnoty do <c>Local.json</c>/ENV.</summary>
    string Hash(string password);

    /// <summary>Overí heslo proti verifieru. Konštantný čas; <c>false</c> pri prázdnom/neplatnom verifieri.</summary>
    bool Verify(string password, string encodedHash);
}
