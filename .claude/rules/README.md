# .claude/rules/ — pravidlá viazané na cesty (path-scoped)

Priečinok je pripravený, zatiaľ **zámerne prázdny** — pravidlá sem pridávaj, až keď
nastane spúšťač (rast `CLAUDE.md` k ~200 riadkom alebo pravidlá špecifické pre jednu
oblasť repa). Kedy/prečo/ako: [docs/development/claude-code.md](../../docs/development/claude-code.md).

## Šablóna pravidla

Súbor `<oblast>.md` s frontmatter určujúcim, pre ktoré cesty sa kontext načíta:

```markdown
---
paths: src/Kyberware.Desktop/**
---

# Pravidlá pre MAUI desktop klienta

- (pravidlá platné len pri práci na týchto súboroch)
```

Kandidáti do budúcna (nepridávať do zásoby):

- `desktop.md` → `src/Kyberware.Desktop/**` — MAUI špecifiká (unpackaged, WinUI odlišnosti)
- `infrastructure.md` → `src/Kyberware.Infrastructure/**` — EF migračné zásady (applied
  migrácie sa nemenia, SchemaVersion bump)
- `docs.md` → `docs/**` — štýl dokumentácie, mkdocs strict pravidlá
