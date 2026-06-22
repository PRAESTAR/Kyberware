#requires -Version 5.1
<#
.SYNOPSIS
    Builds the solution, runs the tests and writes a readable log with the compiled
    version, date and the result of every test (PASS / WARNING / ERROR + message).

.DESCRIPTION
    Part of the Kyberware "Definition of Done" (see docs/development/testing.md):
    every module / feature must have unit tests and all of them must pass without
    errors (at most a compile warning). This script is the reference way to verify
    that and to produce an auditable log.

    The script source is intentionally ASCII-only so it parses identically under
    Windows PowerShell 5.1 (which reads BOM-less .ps1 as legacy ANSI) and PowerShell 7.
    Slovak diacritics coming from test names / error messages are preserved because
    the TRX is loaded via XmlDocument.Load() and the log is written as UTF-8.

    The log contains:
      - compiled version (Directory.Build.props <Version>) + git commit + branch,
      - date and time of the run,
      - number of compile warnings (and their listing, if any),
      - each test: PASS / WARNING (skipped) / ERROR (+ error message),
      - summary (total / passed / skipped / failed) and the overall result.

    Exit code: 0 = build OK and no test ERROR; otherwise 1.

.PARAMETER Configuration
    Build configuration (Debug / Release). Default Debug.

.PARAMETER UnitOnly
    Run only the Kyberware.UnitTests project (no integration tests, which need
    Docker). Otherwise the whole Kyberware.slnx is tested.

.PARAMETER OutputDir
    Where the log and TRX go. Default artifacts/test-logs (git-ignored).

.EXAMPLE
    pwsh ./scripts/run-tests.ps1
    pwsh ./scripts/run-tests.ps1 -UnitOnly -Configuration Release
#>
[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Debug',
    [switch]$UnitOnly,
    [string]$OutputDir
)

$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path

if (-not $OutputDir) { $OutputDir = Join-Path $repoRoot 'artifacts\test-logs' }

function Get-GitValue([string[]]$gitArgs) {
    try {
        $out = & git @gitArgs 2>$null
        if ($LASTEXITCODE -eq 0 -and $out) { return ([string]$out).Trim() }
    } catch { }
    return 'unknown'
}

function Read-XmlFile([string]$path) {
    # XmlDocument.Load honors the file's encoding (BOM / XML declaration / UTF-8 default),
    # unlike Get-Content which defaults to ANSI under Windows PowerShell 5.1.
    $doc = New-Object System.Xml.XmlDocument
    $doc.Load($path)
    return $doc
}

Push-Location $repoRoot
try {
    # --- Version + git metadata ---
    $version = 'unknown'
    $buildProps = Join-Path $repoRoot 'Directory.Build.props'
    if (Test-Path $buildProps) {
        $bp = Read-XmlFile $buildProps
        foreach ($pg in $bp.Project.PropertyGroup) {
            if ($pg.Version) { $version = [string]$pg.Version; break }
        }
    }
    $commit = Get-GitValue @('rev-parse', '--short', 'HEAD')
    $branch = Get-GitValue @('rev-parse', '--abbrev-ref', 'HEAD')

    $now = Get-Date
    $stamp = $now.ToString('yyyyMMdd-HHmmss')
    if ($UnitOnly) {
        $target = 'tests/Kyberware.UnitTests/Kyberware.UnitTests.csproj'
    } else {
        $target = 'Kyberware.slnx'
    }

    New-Item -ItemType Directory -Force -Path $OutputDir | Out-Null
    $trxDir = Join-Path $OutputDir "trx-$stamp"
    New-Item -ItemType Directory -Force -Path $trxDir | Out-Null
    $logFile = Join-Path $OutputDir "test-run-$stamp.log"

    $log = New-Object System.Collections.Generic.List[string]
    function Add-Line([string]$text = '') { $log.Add($text) }

    Add-Line '================================================================'
    Add-Line ' Kyberware - test log'
    Add-Line '================================================================'
    Add-Line ("Version (compiled): {0}" -f $version)
    Add-Line ("Git commit        : {0}" -f $commit)
    Add-Line ("Git branch        : {0}" -f $branch)
    Add-Line ("Date / time       : {0}" -f $now.ToString('yyyy-MM-dd HH:mm:ss zzz'))
    Add-Line ("Configuration     : {0}" -f $Configuration)
    Add-Line ("Target            : {0}" -f $target)
    Add-Line ("Machine / user    : {0} / {1}" -f $env:COMPUTERNAME, $env:USERNAME)
    Add-Line ''

    # --- Build (capture warnings) ---
    Write-Host "==> dotnet build $target -c $Configuration" -ForegroundColor Cyan
    $buildOutput = & dotnet build $target -c $Configuration --nologo 2>&1
    $buildExit = $LASTEXITCODE
    $buildText = ($buildOutput | Out-String)

    $warnCount = 0
    $mw = [regex]::Match($buildText, '(\d+)\s+Warning\(s\)')
    if ($mw.Success) { $warnCount = [int]$mw.Groups[1].Value }
    $errCount = 0
    $me = [regex]::Match($buildText, '(\d+)\s+Error\(s\)')
    if ($me.Success) { $errCount = [int]$me.Groups[1].Value }

    $warningLines = @($buildOutput | Where-Object { $_ -match ':\s+warning\s+[A-Za-z]+\d+' } | Select-Object -Unique)
    $errorLines = @($buildOutput | Where-Object { $_ -match ':\s+error\s+[A-Za-z]+\d+' } | Select-Object -Unique)

    Add-Line '---------------- BUILD ----------------'
    if ($buildExit -eq 0) {
        Add-Line ("Build: OK  (warnings: {0})" -f $warnCount)
    } else {
        Add-Line ("Build: FAILED  (errors: {0}, warnings: {1})" -f $errCount, $warnCount)
    }
    if ($warningLines.Count -gt 0) {
        Add-Line ''
        Add-Line 'Compile warnings:'
        foreach ($w in $warningLines) { Add-Line ("  [WARNING] {0}" -f ([string]$w).Trim()) }
    }
    if ($buildExit -ne 0 -and $errorLines.Count -gt 0) {
        Add-Line ''
        Add-Line 'Compile errors:'
        foreach ($e in $errorLines) { Add-Line ("  [ERROR] {0}" -f ([string]$e).Trim()) }
    }
    Add-Line ''

    $overallOk = $true
    $results = @()

    # --- Security: dependency vulnerability scan (ADR-0008) ---
    Write-Host "==> dotnet list $target package --vulnerable --include-transitive" -ForegroundColor Cyan
    $vulnOutput = & dotnet list $target package --vulnerable --include-transitive 2>&1
    $vulnText = ($vulnOutput | Out-String)
    $vulnLines = @($vulnOutput | Where-Object { $_ -match '^\s*>\s' } | ForEach-Object { ([string]$_).Trim() } | Select-Object -Unique)
    Add-Line '------------- DEPENDENCY AUDIT -------------'
    if ($vulnText -match 'has the following vulnerable packages') {
        $overallOk = $false
        Add-Line ("Vulnerable packages found: {0}" -f $vulnLines.Count)
        foreach ($v in $vulnLines) { Add-Line ("  [VULN] {0}" -f $v) }
    } else {
        Add-Line 'Vulnerable packages: 0 (NuGet audit + dotnet list --vulnerable clean)'
    }
    Add-Line ''

    if ($buildExit -ne 0) {
        $overallOk = $false
        Add-Line '---------------- TESTS ----------------'
        Add-Line 'Tests DID NOT RUN - build failed (fix the compile errors above).'
        Add-Line ''
    } else {
        # --- Tests (TRX logger) ---
        Write-Host "==> dotnet test $target -c $Configuration --no-build" -ForegroundColor Cyan
        & dotnet test $target -c $Configuration --no-build --nologo --results-directory $trxDir --logger 'trx' | Write-Host
        $testExit = $LASTEXITCODE

        $trxFiles = @(Get-ChildItem -Path $trxDir -Filter '*.trx' -ErrorAction SilentlyContinue)
        foreach ($trxFile in $trxFiles) {
            $trx = Read-XmlFile $trxFile.FullName
            $unitResults = $trx.TestRun.Results.UnitTestResult
            if ($null -eq $unitResults) { continue }
            foreach ($r in @($unitResults)) {
                $results += [pscustomobject]@{
                    Name       = [string]$r.testName
                    Outcome    = [string]$r.outcome
                    Duration   = [string]$r.duration
                    Message    = [string]$r.Output.ErrorInfo.Message
                    StackTrace = [string]$r.Output.ErrorInfo.StackTrace
                }
            }
        }

        $passed = @($results | Where-Object { $_.Outcome -eq 'Passed' })
        $skipped = @($results | Where-Object { $_.Outcome -eq 'NotExecuted' })
        $failed = @($results | Where-Object { $_.Outcome -ne 'Passed' -and $_.Outcome -ne 'NotExecuted' })

        Add-Line '---------------- TESTS ----------------'
        Add-Line ("Total: {0}   PASS: {1}   WARNING(skip): {2}   ERROR: {3}" -f $results.Count, $passed.Count, $skipped.Count, $failed.Count)
        Add-Line ''
        foreach ($r in ($results | Sort-Object Name)) {
            switch ($r.Outcome) {
                'Passed'      { $label = 'PASS   ' }
                'NotExecuted' { $label = 'WARNING' }
                default       { $label = 'ERROR  ' }
            }
            Add-Line ("[{0}] {1}" -f $label, $r.Name)
            if ($r.Outcome -eq 'NotExecuted' -and $r.Message) {
                Add-Line ("          skip: {0}" -f $r.Message.Trim())
            }
            if ($label.Trim() -eq 'ERROR') {
                if ($r.Message) { Add-Line ("          message: {0}" -f $r.Message.Trim()) }
                if ($r.StackTrace) {
                    $firstFrame = ($r.StackTrace -split "`n" | Where-Object { $_.Trim() } | Select-Object -First 1)
                    if ($firstFrame) { Add-Line ("          at: {0}" -f $firstFrame.Trim()) }
                }
            }
        }
        Add-Line ''

        if ($failed.Count -gt 0 -or $testExit -ne 0) { $overallOk = $false }
        if ($results.Count -eq 0) {
            Add-Line 'NOTE: no test results found (no test project?).'
            Add-Line ''
        }
    }

    Add-Line '---------------- RESULT ----------------'
    if ($overallOk) {
        Add-Line 'OVERALL: OK'
    } else {
        Add-Line 'OVERALL: FAILURE'
    }
    Add-Line ("Log: {0}" -f $logFile)
    Add-Line ("TRX: {0}" -f $trxDir)

    $logText = ($log -join [Environment]::NewLine)
    Set-Content -Path $logFile -Value $logText -Encoding UTF8
    Copy-Item -Path $logFile -Destination (Join-Path $OutputDir 'latest.log') -Force

    Write-Host ''
    Write-Host $logText
    Write-Host ''
    if ($overallOk) {
        Write-Host "OVERALL: OK  ->  $logFile" -ForegroundColor Green
        exit 0
    } else {
        Write-Host "OVERALL: FAILURE  ->  $logFile" -ForegroundColor Red
        exit 1
    }
}
finally {
    Pop-Location
}
