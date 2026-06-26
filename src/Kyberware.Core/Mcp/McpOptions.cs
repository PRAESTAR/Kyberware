namespace Kyberware.Core.Mcp;

/// <summary>
/// Sekcia <c>Mcp</c> — konfigurácia riadiaceho jadra (ADR-0014). Typový default je
/// <see cref="McpMode.Off"/> (nula vplyvu, ak chýba config); seed v <c>kyberware.json</c> je
/// <c>Passive</c> a pri prvotnej inštalácii sa ponúka voľba.
/// </summary>
public sealed class McpOptions
{
    public const string SectionName = "Mcp";

    /// <summary>Režim MCP. Default <see cref="McpMode.Off"/>.</summary>
    public McpMode Mode { get; init; } = McpMode.Off;

    /// <summary>Správanie pri zlyhaní MCP. Default <see cref="McpFailMode.Open"/>.</summary>
    public McpFailMode FailMode { get; init; } = McpFailMode.Open;

    /// <summary>
    /// Prah rizikového skóre (0–100), od ktorého sa signál loguje ako **alert** (Warning). Default 70.
    /// </summary>
    public int AlertThreshold { get; init; } = 70;

    /// <summary>Dĺžka rolling okna pre baseline (sekundy). Default 60. (Fáza F3.)</summary>
    public int BaselineWindowSeconds { get; init; } = 60;

    /// <summary>
    /// Prah **akumulovaného** rizika subjektu v okne, od ktorého sa odporúča/aplikuje soft throttle.
    /// Default 150. (Fáza F3.)
    /// </summary>
    public int SoftActionThreshold { get; init; } = 150;

    /// <summary>
    /// Prah akumulovaného rizika subjektu, od ktorého sa odporúča/aplikuje **hard block** (403).
    /// Default 250. (Fáza F4.)
    /// </summary>
    public int BlockThreshold { get; init; } = 250;

    /// <summary>Honeypot cesty — request na ne je definitívne škodlivý (riziko 100). (Fáza F5.)</summary>
    public string[] Honeypots { get; init; } = DefaultHoneypots;

    /// <summary>Canary tokeny — ak sa objavia v requeste, ide o únik/zneužitie (riziko 100). (Fáza F5.)</summary>
    public string[] CanaryTokens { get; init; } = [];

    /// <summary>Zapnúť integrity self-check (periodický hash kritických súborov). Default false. (Fáza F5.)</summary>
    public bool IntegrityEnabled { get; init; }

    /// <summary>Interval integrity self-checku v sekundách. Default 300. (Fáza F5.)</summary>
    public int IntegrityIntervalSeconds { get; init; } = 300;

    /// <summary>Súbory na integrity self-check; prázdne → default (entry assembly + kyberware.json). (Fáza F5.)</summary>
    public string[] IntegrityPaths { get; init; } = [];

    /// <summary>
    /// Sealed verifier (Argon2id PHC) master hesla pre **control plane** (ADR-0014). Prázdne =
    /// control plane vypnutý. Hodnota patrí do <c>kyberware.Local.json</c>/ENV — **nikdy do gitu**.
    /// </summary>
    public string ControlVerifier { get; init; } = string.Empty;

    /// <summary>Predvolené honeypot cesty.</summary>
    public static readonly string[] DefaultHoneypots =
    [
        "/.git/config", "/.aws/credentials", "/admin/backup.zip", "/wp-login.php", "/phpinfo.php",
    ];
}
