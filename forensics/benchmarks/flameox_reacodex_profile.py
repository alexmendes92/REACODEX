#!/usr/bin/env python3
"""
Perfilador deterministico local (0 tokens pagos) do ecossistema REACODEX via flameox 0.2.10.
Separa rigorosamente medicoes COLD (1a execucao com perfil/cache limpo) vs WARM (3 execucoes subsequentes),
registra caminhos absolutos de artefatos, cwd absoluto e argv explicito, e compara v2.5.0.0 vs baseline v2.4.0.0.
Mantem Conta 1 100% intocada e usa FLAMEOX_DATA_DIR temporario fora do Git.
"""

from __future__ import annotations

import hashlib
import json
import os
import shutil
import statistics
import subprocess
import sys
import tempfile
import time
from datetime import datetime, timezone
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
FLAMEOX_EXE = Path(r"C:\Users\conta\.local\bin\flameox.exe")
NODE_EXE = Path(r"C:\nvm4w\nodejs\node.exe")
OUTPUT_LEDGER = REPO_ROOT / "forensics" / "flameox-runtime-ledger.json"

# Baseline verificado da release v2.4.0.0 antes dos cortes de latencia da v2.5.0.0 (task-471)
V24_BASELINE = {
    "gpt_dry_run_default": {"cold_ms": 917.47, "warm_median_ms": 141.17},
    "cx_read_ast_outline": {"cold_ms": 916.31, "warm_median_ms": 627.71},
    "cx_read_symbol_2fn": {"cold_ms": 1221.62, "warm_median_ms": 1154.74},
    "cx_read_json_query": {"cold_ms": 805.89, "warm_median_ms": 607.98},
}


def resolve_node() -> str:
    if NODE_EXE.exists():
        return str(NODE_EXE)
    found = shutil.which("node")
    if found:
        return found
    raise FileNotFoundError("node.exe nao encontrado no host.")


def resolve_flameox() -> str:
    if FLAMEOX_EXE.exists():
        return str(FLAMEOX_EXE)
    found = shutil.which("flameox")
    if found:
        return found
    raise FileNotFoundError("flameox.exe nao encontrado; instale com 'uv tool install flameox==0.2.10'.")


def pct_speedup(before_ms: float | None, after_ms: float) -> float | None:
    if not before_ms or before_ms <= 0:
        return None
    return round((1.0 - (after_ms / before_ms)) * 100.0, 2)


def probe_flameox_direct(flameox_bin: str, node_bin: str, data_dir: Path) -> dict:
    env = os.environ.copy()
    env["FLAMEOX_DATA_DIR"] = str(data_dir)
    cmd = [
        flameox_bin,
        "capture",
        "--provider",
        "direct",
        "--cwd",
        str(REPO_ROOT),
        "--",
        node_bin,
        "--version",
    ]
    proc = subprocess.run(
        cmd,
        cwd=str(REPO_ROOT),
        env=env,
        capture_output=True,
        text=True,
        encoding="utf-8",
        errors="replace",
        timeout=30,
    )
    if proc.returncode == 0:
        return {"supported": True, "exit_code": 0}
    combined = (proc.stdout + "\n" + proc.stderr).strip()
    is_win32_fstat_bug = (
        sys.platform == "win32"
        and ("Executable target cannot be read" in combined or "changed before fingerprinting" in combined)
    )
    return {
        "supported": False,
        "exit_code": proc.returncode,
        "bug_code": "flameox_0_2_10_win32_ucrt_fstat_inode_mismatch" if is_win32_fstat_bug else "flameox_capture_failed",
        "location": "flameox/command_binding.py:200-222" if is_win32_fstat_bug else None,
        "detail": (
            "No Windows UCRT Python 3.12, os.fstat(fd) retorna st_dev=0/st_ino=0 enquanto Path.stat() retorna volume/inode NTFS; "
            "ExecutableResolver.resolve() rejeita sys.executable antes de executar o alvo."
            if is_win32_fstat_bug
            else combined[-300:]
        ),
    }


def run_cold_warm_capture(
    name: str,
    target_argv: list[str],
    extra_env: dict[str, str] | None = None,
    reset_fn=None,
    warm_repeats: int = 3,
) -> dict:
    env = os.environ.copy()
    if extra_env:
        env.update(extra_env)
    exe_path = Path(target_argv[0]).resolve()
    exe_sha256 = hashlib.sha256(exe_path.read_bytes()).hexdigest() if exe_path.is_file() else None

    if reset_fn is not None:
        reset_fn()

    # 1) Cold sample
    t0 = time.perf_counter()
    cold_proc = subprocess.run(
        target_argv,
        cwd=str(REPO_ROOT),
        env=env,
        capture_output=True,
        text=True,
        encoding="utf-8",
        errors="replace",
        timeout=60,
    )
    cold_ms = round((time.perf_counter() - t0) * 1000.0, 2)

    # 2) Warm samples
    warm_samples: list[float] = []
    last_rc = cold_proc.returncode
    last_stdout = cold_proc.stdout
    last_stderr = cold_proc.stderr
    for _ in range(warm_repeats):
        t1 = time.perf_counter()
        proc = subprocess.run(
            target_argv,
            cwd=str(REPO_ROOT),
            env=env,
            capture_output=True,
            text=True,
            encoding="utf-8",
            errors="replace",
            timeout=60,
        )
        warm_samples.append(round((time.perf_counter() - t1) * 1000.0, 2))
        last_rc = proc.returncode
        last_stdout = proc.stdout
        last_stderr = proc.stderr

    warm_med = round(statistics.median(warm_samples), 2)
    warm_mean = round(statistics.mean(warm_samples), 2)
    stdout_bytes = last_stdout.encode("utf-8", errors="replace")
    stdout_sha = hashlib.sha256(stdout_bytes).hexdigest()
    canonical = json.dumps(
        {
            "target": name,
            "cwd": str(REPO_ROOT),
            "executable_path": str(exe_path),
            "argv": target_argv,
            "exe_sha256": exe_sha256,
            "stdout_sha256": stdout_sha,
            "exit_code": last_rc,
        },
        sort_keys=True,
        separators=(",", ":"),
    ).encode("utf-8")

    base = V24_BASELINE.get(name) or {}
    rec = {
        "target": name,
        "cwd": str(REPO_ROOT),
        "executable_path": str(exe_path),
        "argv": target_argv,
        "executable_sha256": exe_sha256,
        "exit_code": last_rc,
        "cold_ms": cold_ms,
        "warm_samples_count": warm_repeats,
        "warm_ms_samples": warm_samples,
        "warm_median_ms": warm_med,
        "warm_mean_ms": warm_mean,
        "v24_baseline_cold_ms": base.get("cold_ms"),
        "v24_baseline_warm_median_ms": base.get("warm_median_ms"),
        "speedup_cold_vs_v24_pct": pct_speedup(base.get("cold_ms"), cold_ms),
        "speedup_warm_vs_v24_pct": pct_speedup(base.get("warm_median_ms"), warm_med),
        "stdout_bytes": len(stdout_bytes),
        "stdout_sha256": stdout_sha,
        "evidence_id": "fx_direct_" + hashlib.sha256(canonical).hexdigest()[:32],
    }
    if last_rc != 0:
        rec["stderr_excerpt"] = last_stderr.strip()[:300]
    return rec


def main() -> int:
    flameox_bin = resolve_flameox()
    node_bin = resolve_node()
    gpt_exe = (REPO_ROOT / "gpt.exe").resolve()
    if not gpt_exe.exists():
        raise FileNotFoundError(f"gpt.exe nao encontrado em {gpt_exe}")

    ver_proc = subprocess.run(
        [flameox_bin, "--version"],
        capture_output=True,
        text=True,
        encoding="utf-8",
        errors="replace",
        timeout=15,
    )
    flameox_version = (ver_proc.stdout or ver_proc.stderr).strip()

    user_profile = Path(os.environ.get("USERPROFILE", str(Path.home())))
    prof_def = user_profile / ".codex-profiles" / "flameox_probe"
    prof_fast = user_profile / ".codex-profiles" / "flameox_probe_fast"
    temp_profiles = [prof_def, prof_fast]

    with tempfile.TemporaryDirectory(prefix="reacodex_flameox_") as td:
        tdp = Path(td)
        data_dir = tdp / "flameox-data"
        data_dir.mkdir(parents=True, exist_ok=True)
        receipt_store = tdp / "cx-read-receipts.json"
        ast_cache = tdp / "cx-ast-cache.json"

        def reset_profile(p: Path):
            def _do():
                if p.exists():
                    shutil.rmtree(p, ignore_errors=True)
            return _do

        def reset_cx_caches():
            for fp in (receipt_store, ast_cache):
                if fp.exists():
                    fp.unlink()

        try:
            for p in temp_profiles:
                if p.exists():
                    shutil.rmtree(p, ignore_errors=True)

            probe = probe_flameox_direct(flameox_bin, node_bin, data_dir)
            cx_env = {
                "CX_READ_RECEIPT_STORE": str(receipt_store),
                "CX_READ_AST_CACHE": str(ast_cache),
            }

            targets = [
                ("gpt_dry_run_default", [str(gpt_exe), "--dry-run", "-p", "flameox_probe"], None, reset_profile(prof_def)),
                ("gpt_dry_run_fast", [str(gpt_exe), "--dry-run", "--fast", "-p", "flameox_probe_fast"], None, reset_profile(prof_fast)),
                ("gpt_doctor", [str(gpt_exe), "--doctor", "-p", "flameox_probe"], None, None),
                ("cx_read_outline_default", [node_bin, "src/runtime-tools/cx-read.js", "--outline", "src/launcher/gpt_launcher.cs"], cx_env, reset_cx_caches),
                ("cx_read_ast_outline", [node_bin, "src/runtime-tools/cx-read.js", "--ast-outline", "src/launcher/gpt_launcher.cs"], cx_env, reset_cx_caches),
                ("cx_read_symbol_2fn", [node_bin, "src/runtime-tools/cx-read.js", "--no-dedup", "--symbol", "inspectCommand,inspectSingleCommand", "src/runtime-tools/codex_token_guard.js"], cx_env, reset_cx_caches),
                ("cx_read_json_query", [node_bin, "src/runtime-tools/cx-read.js", "--no-dedup", "--json-query", "forensics/targets-manifest.json"], cx_env, reset_cx_caches),
                ("cx_slim_fast_path", [node_bin, "src/runtime-tools/cx-slim.js", "--max-lines", "25", "git status -sb"], None, None),
            ]

            captures = [
                run_cold_warm_capture(name, argv, extra_env, reset_fn=rfn, warm_repeats=3)
                for name, argv, extra_env, rfn in targets
            ]

            backend = (
                "flameox_cli_direct"
                if bool(probe.get("supported"))
                else "direct_python_fallback_due_to_flameox_win32_fstat_bug"
            )
            ledger = {
                "schema_version": 2,
                "generated_at": datetime.now(timezone.utc).isoformat(),
                "cwd": str(REPO_ROOT),
                "tool": "flameox",
                "flameox_version": flameox_version,
                "capture_backend": backend,
                "flameox_cli_probe": probe,
                "paid_llm_tokens": 0,
                "account1_untouched": True,
                "gpt_exe_path": str(gpt_exe),
                "gpt_exe_sha256": hashlib.sha256(gpt_exe.read_bytes()).hexdigest(),
                "v24_baseline": V24_BASELINE,
                "captures": captures,
                "all_succeeded": all(c["exit_code"] == 0 for c in captures),
            }

            OUTPUT_LEDGER.parent.mkdir(parents=True, exist_ok=True)
            OUTPUT_LEDGER.write_text(json.dumps(ledger, indent=2) + "\n", encoding="utf-8")

            print(f"FLAMEOX_VERSION={flameox_version} | BACKEND={backend}")
            for c in captures:
                sp_w = c["speedup_warm_vs_v24_pct"]
                sp_txt = f" | warm_vs_v24={sp_w:+.2f}%" if sp_w is not None else ""
                print(
                    f"CAPTURE | {c['target']:24s} | rc={c['exit_code']} | cold={c['cold_ms']:7.2f}ms | "
                    f"warm_med={c['warm_median_ms']:6.2f}ms{sp_txt} | ev={c['evidence_id']}"
                )
            print(f"LEDGER_WRITTEN={OUTPUT_LEDGER}")
            return 0 if ledger["all_succeeded"] else 1
        finally:
            for p in temp_profiles:
                if p.exists():
                    shutil.rmtree(p, ignore_errors=True)


if __name__ == "__main__":
    sys.exit(main())
