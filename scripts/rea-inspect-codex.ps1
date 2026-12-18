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

Write-Output "`n=== 2. ESTADO DO LAUNCHER ISOLADO (gpt.exe v2.5 --dry-run & --doctor) ==="
$localGpt = Join-Path (Split-Path -Parent $PSScriptRoot) 'gpt.exe'
$dryOut = (& $localGpt --dry-run 2>&1 | Out-String).Trim()
$dryRc = $LASTEXITCODE
Write-Output $dryOut
Write-Output ("  gpt.exe --dry-run exit=" + $dryRc)
$docOut = (& $localGpt --doctor 2>&1 | Out-String).Trim()
$docRc = $LASTEXITCODE
Write-Output $docOut
Write-Output ("  gpt.exe --doctor exit=" + $docRc)

Write-Output "`n=== 3. REA CLI & AI-MEMORY DISPONIBILIDADE ==="
$reaMjs = 'D:\DESENVOLVIMENTO\npm-global\node_modules\rea-agents\scripts\rea.mjs'
Write-Output ("  REA_MJS_EXISTS=" + (Test-Path -LiteralPath $reaMjs))
& 'C:\Users\conta\.ai-memory\bin\ai-memory.exe' status

Write-Output "`n=== 4. SUITE MORLUTO CLI & INTEGRIDADE ==="
$reaVer = if (Test-Path -LiteralPath $reaMjs) { (& node $reaMjs --version 2>&1 | Out-String).Trim() } else { 'missing' }
Write-Output ("  rea-agents   | version=" + $reaVer + " | min_ok=" + ([bool]($reaVer -match '^7\.\d+\.\d+')))

$ltExe = 'D:\DESENVOLVIMENTO\npm-global\node_modules\leantoken\bin\native\x86_64-pc-windows-msvc\leantoken.exe'
$ltVer = if (Test-Path -LiteralPath $ltExe) { (& $ltExe --version 2>&1 | Out-String).Trim() } else { 'missing' }
Write-Output ("  leantoken    | native_exe=" + (Test-Path -LiteralPath $ltExe) + " | version=" + $ltVer)

$sgCmd = 'D:\DESENVOLVIMENTO\npm-global\smokinggun.cmd'
$sgVer = if (Test-Path -LiteralPath $sgCmd) { (& $sgCmd --version 2>&1 | Out-String).Trim() } else { 'missing' }
Write-Output ("  smokinggun   | version=" + $sgVer)

$fxExe = 'C:\Users\conta\.local\bin\flameox.exe'
$fxVer = if (Test-Path -LiteralPath $fxExe) { (& $fxExe --version 2>&1 | Out-String).Trim() } else { 'missing' }
Write-Output ("  flameox      | version=" + $fxVer)

$gcCmd = 'D:\DESENVOLVIMENTO\npm-global\gitcontribute.cmd'
$gcVer = if (Test-Path -LiteralPath $gcCmd) { ((& $gcCmd metadata 2>&1) | Select-Object -First 1 | Out-String).Trim() } else { 'missing' }
Write-Output ("  gitcontribute| version=" + $gcVer)

$icPkg = 'D:\DESENVOLVIMENTO\npm-global\node_modules\internalcot\package.json'
$icVer = if (Test-Path -LiteralPath $icPkg) { (Get-Content -LiteralPath $icPkg -Raw | ConvertFrom-Json).version } else { 'missing' }
Write-Output ("  internalcot  | version=" + $icVer)
