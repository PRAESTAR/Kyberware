# Claude Code v projekte — štruktúra a rozšírenia

Ako je v repozitári nastavený Claude Code (AI vibecoding tooling), čo z odporúčanej
štruktúry používame dnes a **kedy, prečo a ako** siahnuť po pripravených rozšíreniach.
Záväzné pravidlá pre AI nesie [`CLAUDE.md`](https://github.com/PRAESTAR/Kyberware/blob/develop/CLAUDE.md)
v koreni repa; táto stránka je sprievodca nástrojmi okolo neho.

## Čo používame dnes

| Súbor / priečinok | Účel | Stav |
| --- | --- | --- |
| `CLAUDE.md` | záväzné pravidlá projektu pre AI (< 200 riadkov, odkazy do docs) | ✅ aktívne |
| `.claude/settings.json` | zdieľané permissions (build/test/docs príkazy) + registrácia hookov — **commituje sa** | ✅ aktívne |
| `.claude/settings.local.json` | osobný lokálny stav — **gitignored** | ✅ aktívne |
| `.claude/hooks/check-gstack.sh` | deterministická brána: bez gstacku sa nepracuje (team mode) | ✅ aktívne |
| `.claude/skills/` | projektové runbooky: `/release`, `/novy-modul`, `frontend-design` | ✅ aktívne |
| `.claude/launch.json` | dev servery pre preview (api, docs) | ✅ aktívne |
| auto-memory (`MEMORY.md`) | Claude Code si drží pamäť **mimo repa** (`~/.claude/projects/<repo>/memory/`) — do repa sa nekopíruje | ✅ aktívne |

## Pripravené rozšírenia — kedy, prečo, ako

Nasledujúce časti odporúčanej štruktúry **zámerne zatiaľ nepoužívame** — pridávajú sa,
až keď nastane ich spúšťač. Príprava (gitignore vzory, šablóny) je hotová, takže
zavedenie je otázka minút.

### `CLAUDE.local.md` — osobné inštrukcie (pripravené)

- **Čo:** osobné AI inštrukcie jedného vývojára navyše k tímovému `CLAUDE.md` — gitignored,
  nikdy sa necommituje.
- **Kedy:** keď má niekto osobné preferencie, ktoré nepatria do tímových pravidiel
  (štýl odpovedí, lokálne cesty, vlastné poznámky k rozpracovanej úlohe).
- **Prečo:** tímové pravidlá zostávajú čisté; osobné sa nebijú v git histórii.
- **Ako:** skopíruj šablónu a uprav:

    ```powershell
    Copy-Item CLAUDE.local.md.example CLAUDE.local.md
    ```

    Vzor v `.gitignore` už existuje — súbor sa nikdy necommitne.

### `.claude/rules/` — pravidlá viazané na cesty (pripravené)

- **Čo:** extra kontext, ktorý sa načíta **len pri práci na súboroch zodpovedajúcich vzoru**
  (path-scoped) — nezaťažuje kontext pri ostatnej práci.
- **Kedy:** spúšťač je rast `CLAUDE.md` k hranici ~200 riadkov, alebo pravidlá špecifické
  pre jednu oblasť: MAUI špecifiká pre `src/Kyberware.Desktop/**`, EF/migračné zásady pre
  `src/Kyberware.Infrastructure/**`, štýl dokumentácie pre `docs/**`.
- **Prečo:** krátky hlavný `CLAUDE.md` = presnejšie AI; oblastné detaily neplatia globálne.
- **Ako:** pridaj `.claude/rules/<oblast>.md` podľa šablóny v
  [`.claude/rules/README.md`](https://github.com/PRAESTAR/Kyberware/blob/develop/.claude/rules/README.md).

### `.mcp.json` — projektové MCP servery (len zdokumentované)

- **Čo:** zoznam MCP serverov zdieľaný celým tímom (žije v koreni repa, commituje sa).
- **Kedy:** keď tím potrebuje spoločný nástroj cez MCP — napr. prístup k internej DB,
  ticketovaciemu systému alebo firemnému API priamo z Claude Code.
- **Prečo v koreni:** každý, kto repo otvorí, dostane rovnaké nástroje automaticky.
- **Ako:** vytvor `.mcp.json` až s prvým serverom (prázdny súbor je horší než žiadny):

    ```json
    { "mcpServers": { "nazov": { "command": "...", "args": ["..."] } } }
    ```

    Tajomstvá serverov **nikdy do súboru** — cez ENV, rovnaká doktrína ako `kyberware.Local.json`.

### `.claude/hooks/` — ďalšie deterministické hooky (čiastočne aktívne)

- **Čo:** skripty, ktoré bežia **garantovane** pri udalostiach (pred/po nástroji, štart session) —
  na rozdiel od inštrukcií v CLAUDE.md ich nemožno „zabudnúť".
- **Kedy:** keď pravidlo musí byť vynútené, nie odporúčané. Kandidáti pre nás:
  `PostToolUse` → `dotnet format` po každom edite `.cs`; `PreToolUse` → blokovanie
  `git push --force` na master/develop (doktrína z CLAUDE.md ako tvrdá poistka).
- **Prečo:** hook je spoľahlivostná vrstva — funguje aj keď AI inštrukciu prehliadne.
- **Ako:** skript do `.claude/hooks/` + registrácia v `.claude/settings.json` (viď existujúci
  `check-gstack.sh` ako vzor). Hooky píš ASCII-only (PowerShell/bash konvencie repa).

### `.claude/agents/` — vlastné subagenty (len zdokumentované)

- **Čo:** špecializovaný agent s vlastným kontextom, promptom a obmedzenými nástrojmi.
- **Kedy:** opakovaná izolovaná rola — napr. `security-auditor` (len čítanie + grep, audituje
  podľa ADR-0008/0011/0014) alebo `migration-writer` (EF migrácie podľa našich zásad).
- **Prečo:** izolovaný kontext = konzistentný výkon roly bez balastu hlavnej konverzácie;
  obmedzené nástroje = menšie riziko.
- **Ako:** `.claude/agents/<nazov>.md` s frontmatter:

    ```markdown
    ---
    name: security-auditor
    description: Kedy tohto agenta pouzit...
    tools: Read, Grep, Glob
    ---
    Systemovy prompt roly...
    ```

### `.claude/output-styles/` — formáty odpovedí (len zdokumentované)

- **Čo:** pomenovaný štýl odpovedí (napr. exekutívny brief — najprv záver, potom dôvody).
- **Kedy:** ak vznikne opakovaná potreba špecifického formátu výstupov (reporty pre vedenie).
- **Prečo/Ako:** `.claude/output-styles/<nazov>.md`; zatiaľ bez use-casu — nepridávať do zásoby.

### `.claude/commands/` — slash príkazy (nepoužívať)

Legacy mechanizmus — **nahradený skillmi** (`.claude/skills/`). Nové runbooky pridávaj ako
skill s `SKILL.md`, nie ako command.

## Zásady

1. **Nič „do zásoby"** — rozšírenie sa pridáva, až keď nastane jeho spúšťač (preto sú
   `agents/`, `output-styles/` a `.mcp.json` len zdokumentované, nie založené).
2. **Commituje sa tímové, ignoruje osobné** — `settings.json`, `skills/`, `rules/` áno;
   `settings.local.json`, `CLAUDE.local.md` nikdy.
3. **CLAUDE.md drž pod ~200 riadkami** — detaily patria do docs (odkazy) alebo `rules/`.
4. **Pri zmene doktríny aktualizuj oba svety** — `CLAUDE.md` (AI) aj
   [`guidelines.md`](guidelines.md) (ľudia).
