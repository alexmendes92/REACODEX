# Wrapper somente-leitura para gitcontribute 3.0.2 (radar offline de issues/PRs e busca de codigo em openai/codex)
# Banco SQLite mantido exclusivamente em %LOCALAPPDATA%\gitcontribute\Data\gitcontribute.db (fora do Git, zero mutacao no GitHub).
param(
    [ValidateSet('Doctor', 'SyncContext', 'Radar', 'SearchCode')]
    [string]$Action = 'Doctor',
    [string]$Repo = 'openai/codex',
    [string]$Query = 'compact',
    [int]$Limit = 10
)
$ErrorActionPreference = 'Stop'

$gcCmd = 'D:\DESENVOLVIMENTO\npm-global\gitcontribute.cmd'
if (-not (Test-Path -LiteralPath $gcCmd)) {
    $found = Get-Command gitcontribute -ErrorAction SilentlyContinue
    if (-not $found) { throw 'gitcontribute CLI nao encontrado; instale com npm install -g gitcontribute@3.0.2' }
    $gcCmd = $found.Source
}

switch ($Action) {
    'Doctor' {
        Write-Output '=== GITCONTRIBUTE METADATA ==='
        & $gcCmd metadata
        if ($LASTEXITCODE -ne 0) { throw "gitcontribute metadata falhou ($LASTEXITCODE)" }

        Write-Output "`n=== GITCONTRIBUTE DOCTOR (OFFLINE SAFE) ==="
        $docOut = & $gcCmd doctor --json 2>&1
        $docRc = $LASTEXITCODE
        Write-Output ($docOut | Out-String).Trim()
        Write-Output ("DOCTOR_RAW_RC=" + $docRc)
        # Em modo offline/sem token GitHub, doctor sem --strict informa status local sem bloquear o pipeline.
        exit 0
    }
    'SyncContext' {
        Write-Output ("=== GITCONTRIBUTE SYNC-CONTEXT ($Repo) ===")
        & $gcCmd archive sync-context $Repo
        if ($LASTEXITCODE -ne 0) { throw "gitcontribute archive sync-context falhou ($LASTEXITCODE)" }
    }
    'Radar' {
        Write-Output ("=== GITCONTRIBUTE RADAR ($Repo | limit=$Limit) ===")
        & $gcCmd radar $Repo --limit $Limit
        if ($LASTEXITCODE -ne 0) { throw "gitcontribute radar falhou ($LASTEXITCODE)" }
    }
    'SearchCode' {
        Write-Output ("=== GITCONTRIBUTE SEARCH CODE ($Repo | q=$Query) ===")
        & $gcCmd search code $Query --repo $Repo
        if ($LASTEXITCODE -ne 0) { throw "gitcontribute search code falhou ($LASTEXITCODE)" }
    }
}
