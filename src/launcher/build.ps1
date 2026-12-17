# Compila src/launcher/gpt_launcher.cs e sincroniza os 3 binarios gpt.exe + codigo-fonte em .codex/tools
param(
    [bool]$Deploy = $true,
    [switch]$NoDeploy
)
if ($NoDeploy) { $Deploy = $false }
$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
if (-not (Test-Path -LiteralPath (Join-Path $repoRoot 'src\launcher\gpt_launcher.cs'))) {
    $repoRoot = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
}
$srcCs = Join-Path $repoRoot 'src\launcher\gpt_launcher.cs'
$outDir = Join-Path $repoRoot 'dist'
New-Item -ItemType Directory -Path $outDir -Force | Out-Null
$builtExe = Join-Path $outDir 'gpt.exe'

$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
& $csc /nologo /target:winexe /platform:x64 /highentropyva+ /optimize+ /r:System.Windows.Forms.dll ("/out:" + $builtExe) $srcCs
if ($LASTEXITCODE -ne 0) { throw "Falha na compilacao csc.exe ($LASTEXITCODE)" }

$hash = (Get-FileHash -LiteralPath $builtExe -Algorithm SHA256).Hash
Write-Output ("BUILT_OK=" + $builtExe + " | SHA256=" + $hash)

if ($Deploy) {
    Copy-Item -LiteralPath $srcCs -Destination 'c:\Users\conta\.codex\tools\gpt_launcher.cs' -Force
    foreach ($dst in @(
        'c:\Users\conta\.codex\tools\gpt.exe',
        'C:\Users\conta\AppData\Local\agy\bin\gpt.exe',
        'C:\Users\conta\Desktop\gpt.exe'
    )) {
        Copy-Item -LiteralPath $builtExe -Destination $dst -Force
        $dh = (Get-FileHash -LiteralPath $dst -Algorithm SHA256).Hash
        if ($dh -ne $hash) { throw "Divergencia de hash em $dst" }
        Write-Output ("DEPLOYED_OK=" + $dst)
    }
}
