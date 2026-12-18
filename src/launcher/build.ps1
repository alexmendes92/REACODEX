# Compila src/launcher/gpt_launcher.cs v2.6.1.0 com recursos embarcados (cx-read v2.6.1, cx-ui v2.6.1, cx-slim v2.6.1, codex_token_guard v2.6.1)
# e gera C:\Users\conta\Projetos\REACODEX\gpt.exe (+ dist\gpt.exe), preservando Conta 1 (C:\Users\conta\.codex) 100% intocada.
param(
    [switch]$DeployGlobal
)
$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
if (-not (Test-Path -LiteralPath (Join-Path $repoRoot 'src\launcher\gpt_launcher.cs'))) {
    $repoRoot = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
}

$srcCs = Join-Path $repoRoot 'src\launcher\gpt_launcher.cs'
$toolsDir = Join-Path $repoRoot 'src\runtime-tools'
$outDir = Join-Path $repoRoot 'dist'
New-Item -ItemType Directory -Path $outDir -Force | Out-Null

$builtExe = Join-Path $outDir 'gpt.exe'
$rootExe = Join-Path $repoRoot 'gpt.exe'

$resRead = "/resource:" + (Join-Path $toolsDir 'cx-read.js') + ",GptMultiLauncher.cx-read.js"
$resUi = "/resource:" + (Join-Path $toolsDir 'cx-ui.js') + ",GptMultiLauncher.cx-ui.js"
$resSlim = "/resource:" + (Join-Path $toolsDir 'cx-slim.js') + ",GptMultiLauncher.cx-slim.js"
$resGuard = "/resource:" + (Join-Path $toolsDir 'codex_token_guard.js') + ",GptMultiLauncher.codex_token_guard.js"

$cscArgs = New-Object System.Collections.Generic.List[string]
foreach ($a in @(
    '/nologo',
    '/target:winexe',
    '/platform:x64',
    '/highentropyva+',
    '/optimize+',
    '/r:System.Windows.Forms.dll',
    $resRead,
    $resUi,
    $resSlim,
    $resGuard
)) {
    $cscArgs.Add($a)
}

# Se existir icon-chatgpt.ico no pacote MSIX do Codex Desktop (via AppModel Registry), incorpora no executavel personalizado
$pkgKey = Get-ChildItem -LiteralPath 'HKCU:\Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\Repository\Packages' -ErrorAction SilentlyContinue |
    Where-Object { $_.PSChildName -like 'OpenAI.Codex_*' } |
    Sort-Object PSChildName -Descending |
    Select-Object -First 1
if ($pkgKey) {
    $pkgRoot = (Get-ItemProperty -LiteralPath $pkgKey.PSPath -ErrorAction SilentlyContinue).PackageRootFolder
    if ($pkgRoot) {
        foreach ($icoName in @('icon-chatgpt.ico', 'chatgpt-app-dark.ico')) {
            $icoCandidate = Join-Path $pkgRoot ("app\resources\" + $icoName)
            if (Test-Path -LiteralPath $icoCandidate) {
                $cscArgs.Add("/win32icon:" + $icoCandidate)
                break
            }
        }
    }
}

$cscArgs.Add("/out:" + $builtExe)
$cscArgs.Add($srcCs)

$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
& $csc @cscArgs
if ($LASTEXITCODE -ne 0) { throw "Falha na compilacao csc.exe ($LASTEXITCODE)" }

$hash = (Get-FileHash -LiteralPath $builtExe -Algorithm SHA256).Hash
Write-Output ("BUILT_OK=v2.6.1.0 | " + $builtExe + " | SHA256=" + $hash)

Copy-Item -LiteralPath $builtExe -Destination $rootExe -Force
$rootHash = (Get-FileHash -LiteralPath $rootExe -Algorithm SHA256).Hash
if ($rootHash -ne $hash) { throw "Divergencia de hash em $rootExe" }
Write-Output ("ROOT_EXE_OK=v2.6.1.0 | " + $rootExe + " | SHA256=" + $rootHash)

if ($DeployGlobal) {
    # Nota: Jamais escreve em C:\Users\conta\.codex (Conta 1 somente-leitura estrita conforme AGENTS.md)
    foreach ($dst in @(
        'C:\Users\conta\AppData\Local\agy\bin\gpt.exe',
        'C:\Users\conta\Desktop\gpt.exe'
    )) {
        Copy-Item -LiteralPath $builtExe -Destination $dst -Force
        $dh = (Get-FileHash -LiteralPath $dst -Algorithm SHA256).Hash
        if ($dh -ne $hash) { throw "Divergencia de hash em $dst" }
        Write-Output ("DEPLOYED_GLOBAL_OK=" + $dst)
    }
}
