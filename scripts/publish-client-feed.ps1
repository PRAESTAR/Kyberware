<#
.SYNOPSIS
    Prenesie vydanie desktop klienta (GitHub Release s tagom klient-X.Y.Z) do update feed
    priecinka na internom IIS serveri (ADR-0020, docs/deployment/client-delivery.md).

.DESCRIPTION
    Skript sa spusta NA IIS SERVERI (alebo stroji s pristupom k feed priecinku).
    Stiahne assety GitHub Release cez gh CLI (Setup.exe, full/delta .nupkg, releases.win.json)
    a skopiruje ich do feed priecinka, z ktoreho klienti citaju aktualizacie.

    Stare .nupkg subory vo feede NECHAVA - delta balicky na ne odkazuju a Velopack
    klient ich potrebuje pri postupnych updatoch.

    Vyzaduje: gh CLI prihlasene na repo (gh auth login), Windows PowerShell 5.1 alebo PowerShell 7.

.PARAMETER Repo
    GitHub repozitar v tvare owner/nazov. Default: PRAESTAR/Kyberware.

.PARAMETER Tag
    Tag vydania (klient-X.Y.Z). Ked chyba, pouzije sa najnovsi release s tagom klient-*.

.PARAMETER FeedPath
    Cielovy feed priecinok na IIS. Default: C:\inetpub\kyberware-klient-feed.

.EXAMPLE
    .\publish-client-feed.ps1
    .\publish-client-feed.ps1 -Tag klient-0.2.0 -FeedPath D:\feeds\kyberware-klient
#>
param(
    [string]$Repo = "PRAESTAR/Kyberware",
    [string]$Tag = "",
    [string]$FeedPath = "C:\inetpub\kyberware-klient-feed"
)

$ErrorActionPreference = "Stop"

if (-not (Get-Command gh -ErrorAction SilentlyContinue)) {
    throw "gh CLI nie je nainstalovane alebo nie je v PATH (https://cli.github.com)."
}

if ($Tag -eq "") {
    $Tag = gh release list --repo $Repo --limit 50 --json tagName --jq '[.[].tagName | select(startswith("klient-"))][0]'
    if ($LASTEXITCODE -ne 0 -or -not $Tag) {
        throw "Nenasiel sa ziadny GitHub Release s tagom klient-*. Spusti najprv CI (tag klient-X.Y.Z)."
    }
}

Write-Output ("Vydanie: " + $Tag + " (repo " + $Repo + ")")

if (-not (Test-Path $FeedPath)) {
    New-Item -ItemType Directory -Force $FeedPath | Out-Null
    Write-Output ("Vytvoreny feed priecinok: " + $FeedPath)
}

$tempDir = Join-Path $env:TEMP ("kyberware-klient-feed-" + [Guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Force $tempDir | Out-Null

try {
    gh release download $Tag --repo $Repo --dir $tempDir
    if ($LASTEXITCODE -ne 0) {
        throw ("gh release download zlyhal (exit " + $LASTEXITCODE + ").")
    }

    $assets = Get-ChildItem $tempDir -File
    if ($assets.Count -eq 0) {
        throw ("Release " + $Tag + " nema ziadne assety - zbehol klient-release workflow?")
    }

    foreach ($file in $assets) {
        Copy-Item $file.FullName (Join-Path $FeedPath $file.Name) -Force
        Write-Output ("  -> " + $file.Name)
    }

    Write-Output ""
    Write-Output ("OK: " + $assets.Count + " suborov z " + $Tag + " nasadenych do " + $FeedPath)
    Write-Output "Klienti si novu verziu vsimnu pri najblizsej kontrole (start appky alebo tik po 4 h)."
}
finally {
    try { Remove-Item -Recurse -Force $tempDir -ErrorAction Stop } catch {}
}
