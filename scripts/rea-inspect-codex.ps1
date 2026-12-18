# Diagnostico forense somente-leitura do ecossistema OpenAI Codex + Conta 1 + REA CLI
$ErrorActionPreference = 'Stop'
Write-Output '=== 1. VERIFICACAO SOMENTE-LEITURA DA CONTA 1 (INTOCADA) ==='
foreach ($p in @(
    'C:\Users\conta\.codex\config.toml',
    'C:\Users\conta\.codex\AGENTS.md',
    'C:\Users\conta\.codex\.codex-global-state.sqlite',
    'C:\Users\conta\AppData\Roaming\Codex'
)) {
    $exists = Test-Path -LiteralPath $p
    $info = if ($exists -and -not (Get-Item -LiteralPath $p).PSIsContainer) { (Get-Item -LiteralPath $p).LastWriteTime.ToString('s') } else { 'dir/na' }
    Write-Output ("  CONTA1 | exists=" + $exists + " | mtime=" + $info + " | " + $p)
}

Write-Output "`n=== 2. ESTADO DO LAUNCHER ISOLADO (gpt.exe v2.0 --dry-run) ==="
$localGpt = Join-Path (Split-Path -Parent $PSScriptRoot) 'gpt.exe'
$p = Start-Process -FilePath $localGpt -ArgumentList '--dry-run' -Wait -PassThru -NoNewWindow
Write-Output ("  gpt.exe --dry-run exit=" + $p.ExitCode)

Write-Output "`n=== 3. REA CLI & AI-MEMORY DISPONIBILIDADE ==="
$reaMjs = 'D:\DESENVOLVIMENTO\npm-global\node_modules\rea-agents\scripts\rea.mjs'
Write-Output ("  REA_MJS_EXISTS=" + (Test-Path -LiteralPath $reaMjs))
& 'C:\Users\conta\.ai-memory\bin\ai-memory.exe' status
