# Varredura estatica offline de hotspots O(N^2) via smokinggun 5.0.0 (web-tree-sitter WASM + SCIP)
# Somente-leitura; jamais modifica arquivos do alvo nem toca na Conta 1.
param(
    [string]$TargetPath = '',
    [string]$OutputJson = ''
)
$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
Set-Location -LiteralPath $repoRoot

$sgCmd = 'D:\DESENVOLVIMENTO\npm-global\smokinggun.cmd'
if (-not (Test-Path -LiteralPath $sgCmd)) {
    $found = Get-Command smokinggun -ErrorAction SilentlyContinue
    if (-not $found) { throw 'smokinggun CLI nao encontrado; instale com npm install -g smokinggun@5.0.0' }
    $sgCmd = $found.Source
}

$scanTarget = if ([string]::IsNullOrWhiteSpace($TargetPath)) { $repoRoot } else { $TargetPath }
$outFile = if ([string]::IsNullOrWhiteSpace($OutputJson)) { Join-Path $repoRoot 'forensics\smokinggun-hotspots.json' } else { $OutputJson }
$tmpRaw = Join-Path ([System.IO.Path]::GetTempPath()) ("reacodex_smokinggun_" + [System.Guid]::NewGuid().ToString('N') + ".json")

try {
    $sgArgs = New-Object System.Collections.Generic.List[string]
    $sgArgs.Add('scan')
    $sgArgs.Add($scanTarget)
    $sgArgs.Add('--source-profile')
    $sgArgs.Add('all')
    $sgArgs.Add('--format')
    $sgArgs.Add('json')
    $sgArgs.Add('--non-interactive')
    $sgArgs.Add('--no-color')
    $sgArgs.Add('--quiet')
    $sgArgs.Add('--output')
    $sgArgs.Add($tmpRaw)

    if ([string]::IsNullOrWhiteSpace($TargetPath)) {
        $sgArgs.Add('--only')
        $sgArgs.Add('src')
        $sgArgs.Add('--only')
        $sgArgs.Add('forensics/benchmarks')
    }

    $null = & $sgCmd @sgArgs
    $sgExit = $LASTEXITCODE
    if ($sgExit -ne 0 -and -not (Test-Path -LiteralPath $tmpRaw)) {
        throw "smokinggun scan falhou (exit=$sgExit)"
    }

    $sgVersion = (& $sgCmd --version | Out-String).Trim()
    $pyCode = @"
import json, pathlib, sys
from datetime import datetime, timezone

raw_path = pathlib.Path(sys.argv[1])
out_path = pathlib.Path(sys.argv[2])
target_label = sys.argv[3]
sg_ver = sys.argv[4]

data = json.loads(raw_path.read_text(encoding='utf-8'))
findings = data.get('findings') or data.get('results') or []
if not isinstance(findings, list):
    findings = []

by_rule = {}
by_sev = {}
top_findings = []
for f in findings:
    if not isinstance(f, dict):
        continue
    rule = str(f.get('ruleId') or f.get('rule_id') or f.get('rule') or 'unknown')
    sev = str(f.get('severity') or 'info')
    by_rule[rule] = by_rule.get(rule, 0) + 1
    by_sev[sev] = by_sev.get(sev, 0) + 1
    if len(top_findings) < 25:
        loc = f.get('location') or {}
        top_findings.append({
            'rule_id': rule,
            'severity': sev,
            'file': f.get('file') or f.get('path') or (loc.get('path') if isinstance(loc, dict) else None),
            'line': f.get('line') or (loc.get('startLine') if isinstance(loc, dict) else None) or (loc.get('line') if isinstance(loc, dict) else None),
            'message': str(f.get('message') or f.get('summary') or '')[:180],
        })

summary = {
    'schema_version': 1,
    'generated_at': datetime.now(timezone.utc).isoformat(),
    'tool': 'smokinggun',
    'version': sg_ver,
    'target': target_label,
    'read_only_offline': True,
    'raw_top_level_keys': sorted(list(data.keys())) if isinstance(data, dict) else [],
    'coverage': data.get('coverage') if isinstance(data, dict) else None,
    'total_findings': len(findings),
    'by_severity': by_sev,
    'by_rule': by_rule,
    'top_findings': top_findings,
}
out_path.parent.mkdir(parents=True, exist_ok=True)
out_path.write_text(json.dumps(summary, indent=2) + '\n', encoding='utf-8')
print(f"SMOKINGGUN_OK | version={sg_ver} | findings={len(findings)} | out={out_path}")
"@
    $pyTmp = Join-Path ([System.IO.Path]::GetTempPath()) ("reacodex_sg_sum_" + [System.Guid]::NewGuid().ToString('N') + ".py")
    [System.IO.File]::WriteAllText($pyTmp, $pyCode, (New-Object System.Text.UTF8Encoding($false)))
    try {
        $targetDisplay = if ([string]::IsNullOrWhiteSpace($TargetPath)) { 'REACODEX (src + forensics/benchmarks)' } else { $TargetPath }
        & python $pyTmp $tmpRaw $outFile $targetDisplay $sgVersion
        if ($LASTEXITCODE -ne 0) { throw "Falha ao sumarizar saida JSON do smokinggun ($LASTEXITCODE)" }
    } finally {
        Remove-Item -LiteralPath $pyTmp -Force -ErrorAction SilentlyContinue
    }
} finally {
    Remove-Item -LiteralPath $tmpRaw -Force -ErrorAction SilentlyContinue
}
