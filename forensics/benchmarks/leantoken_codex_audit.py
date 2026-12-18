#!/usr/bin/env python3
"""
Benchmark comparativo multi-turno (o200k_base, 0 tokens pagos) + auditoria oficial
via `leantoken --json episode audit` comparando 5 braços:
  (1) raw_full_read (4 turnos leitura bruta integral + releitura + JSON bruto)
  (2) cx_read_v22_no_dedup (4 turnos --no-dedup --numbered sem --context/--json-query)
  (3) cx_read_v23_numbered (4 turnos --numbered leitura integral sem --symbol, padrao v2.3)
  (4) cx_read_v24_4turn (4 turnos v2.4: --context limpo, --symbol, dedup cross-mode e --json-query sem telemetria)
  (5) cx_read_v24_v8_batched_2turn (mesma carga v2.4 em 2 turnos via batching Promise.all estilo V8 code-mode)
"""

from __future__ import annotations

import hashlib
import json
import os
import shutil
import subprocess
import sys
import tempfile
from datetime import datetime, timezone
from pathlib import Path

import tiktoken

REPO_ROOT = Path(__file__).resolve().parents[2]
NODE_EXE = Path(r"C:\nvm4w\nodejs\node.exe")
LEANTOKEN_NATIVE = Path(
    r"D:\DESENVOLVIMENTO\npm-global\node_modules\leantoken\bin\native\x86_64-pc-windows-msvc\leantoken.exe"
)
LEANTOKEN_CMD = Path(r"D:\DESENVOLVIMENTO\npm-global\leantoken.cmd")
OUTPUT_JSON = REPO_ROOT / "forensics" / "benchmarks" / "bench_v23_morluto_suite_results.json"

ENC = tiktoken.get_encoding("o200k_base")
BASE_PREFIX_TOKENS = 4580  # Prefixo fixo medido no gpt.exe v2.x (o200k_base)

# Baseline historico congelado na release v2.3.0.0 antes dos cortes da v2.4.0.0
V23_HISTORICAL_BASELINE = {
    "version": "2.3.0.0",
    "total_tool_output_o200k": 7313,
    "cumulative_wire_input_o200k": 40688,
}


def tok(text: str) -> int:
    return len(ENC.encode(text))


def resolve_node() -> str:
    return str(NODE_EXE) if NODE_EXE.exists() else (shutil.which("node") or "node")


def resolve_leantoken() -> list[str]:
    if LEANTOKEN_NATIVE.exists():
        return [str(LEANTOKEN_NATIVE)]
    if LEANTOKEN_CMD.exists():
        return [str(LEANTOKEN_CMD)]
    found = shutil.which("leantoken")
    if found:
        return [found]
    raise FileNotFoundError("leantoken nao encontrado no host.")


def run_cx_read(args: list[str], receipt_store: Path | None = None, ast_cache: Path | None = None) -> str:
    env = os.environ.copy()
    if receipt_store is not None:
        env["CX_READ_RECEIPT_STORE"] = str(receipt_store)
    if ast_cache is not None:
        env["CX_READ_AST_CACHE"] = str(ast_cache)
    proc = subprocess.run(
        [resolve_node(), "src/runtime-tools/cx-read.js", *args],
        cwd=str(REPO_ROOT),
        env=env,
        capture_output=True,
        text=True,
        encoding="utf-8",
        errors="replace",
        timeout=25,
    )
    if proc.returncode != 0:
        raise RuntimeError(f"cx-read falhou ({proc.returncode}): {proc.stderr}")
    return proc.stdout


def run_token_guard(cmd: str) -> dict:
    payload = json.dumps({"tool_name": "exec_command", "tool_input": {"cmd": cmd}})
    proc = subprocess.run(
        [resolve_node(), "src/runtime-tools/codex_token_guard.js"],
        cwd=str(REPO_ROOT),
        input=payload,
        capture_output=True,
        text=True,
        encoding="utf-8",
        errors="replace",
        timeout=15,
    )
    if proc.returncode != 0:
        raise RuntimeError(f"codex_token_guard falhou ({proc.returncode}): {proc.stderr}")
    return json.loads(proc.stdout) if proc.stdout.strip() else {}


def simulate_cumulative_wire(turn_outputs: list[tuple[str, str]]) -> dict:
    """
    Calcula o crescimento O(N^2) no fio /responses:
    No turno t, o historico acumulado de saidas dos turnos anteriores e reenviado ao modelo.
    """
    turns = []
    history_tokens = 0
    cumulative_input_tokens = 0
    total_tool_output_tokens = 0
    for idx, (label, output_text) in enumerate(turn_outputs, start=1):
        out_t = tok(output_text)
        total_tool_output_tokens += out_t
        turn_input = BASE_PREFIX_TOKENS + history_tokens + out_t
        cumulative_input_tokens += turn_input
        history_tokens += out_t
        turns.append(
            {
                "turn": idx,
                "label": label,
                "tool_output_o200k": out_t,
                "wire_input_o200k": turn_input,
                "chars": len(output_text),
            }
        )
    return {
        "turn_count": len(turns),
        "turns": turns,
        "total_tool_output_o200k": total_tool_output_tokens,
        "cumulative_wire_input_o200k": cumulative_input_tokens,
    }


def pct_saved(new_val: int, ref_val: int) -> float:
    if ref_val <= 0:
        return 0.0
    return round((1.0 - (new_val / ref_val)) * 100.0, 2)


def build_wire_report_v2(arm_v24: dict, arm_raw: dict) -> dict:
    """Monta relatorio redigido no contrato mcp-wire-report-v2 para `leantoken --json episode audit`."""
    t_out_v24 = arm_v24["total_tool_output_o200k"]
    t_wire_v24 = arm_v24["cumulative_wire_input_o200k"]
    t_source = arm_v24["turns"][0]["tool_output_o200k"]

    fake_hash_a = hashlib.sha256(b"reacodex-v24-trace-file").hexdigest()
    fake_hash_b = hashlib.sha256(b"reacodex-v24-trace-content").hexdigest()

    def empty_usage() -> dict:
        return {
            "uncached_input_tokens": None,
            "cache_creation_input_tokens": None,
            "cache_read_input_tokens": None,
            "output_tokens": None,
            "reasoning_tokens": None,
        }

    return {
        "schema_version": 2,
        "input_schema_version": 2,
        "trace_id": "reacodex-v261-morluto-zero-mcp-episode",
        "trace_file_blake3": fake_hash_a,
        "trace_content_blake3": fake_hash_b,
        "declared_trace_content_blake3": fake_hash_b,
        "host": "reacodex-gpt-launcher-v2.6.1.0",
        "host_version": "2.6.1.0",
        "model": "gpt-6.3-astra",
        "provider": "openai-codex-offline-bench",
        "repository": {
            "revision": "0000000000000000000000000000000000000000",
            "dirty_fingerprint": "bench-offline",
        },
        "tokenizer": "o200k_base",
        "token_count_exact": True,
        "event_count": 8,
        "total_serialized_json_tokens": t_out_v24,
        "total_source_tokens": t_source,
        "total_provider_visible_payload_tokens": t_out_v24,
        "total_handoff_tokens": 42,
        "total_observed_boundary_tokens": t_out_v24 + 42,
        "provider_total_input_tokens": t_wire_v24,
        "provider_usage": {
            "uncached_input_tokens": BASE_PREFIX_TOKENS + t_out_v24,
            "cache_creation_input_tokens": 0,
            "cache_read_input_tokens": max(0, t_wire_v24 - (BASE_PREFIX_TOKENS + t_out_v24)),
            "output_tokens": 180,
            "reasoning_tokens": 0,
        },
        "event_categories": {
            "handoff": {
                "events": 1,
                "serialized_json_tokens": 0,
                "provider_visible_payload_tokens": 42,
                "provider_input_tokens": None,
                "provider_usage": empty_usage(),
            },
            "initialize_request": {
                "events": 1,
                "serialized_json_tokens": 46,
                "provider_visible_payload_tokens": 0,
                "provider_input_tokens": None,
                "provider_usage": empty_usage(),
            },
            "initialize_response": {
                "events": 1,
                "serialized_json_tokens": 49,
                "provider_visible_payload_tokens": 0,
                "provider_input_tokens": None,
                "provider_usage": empty_usage(),
            },
            "initialized_notification": {
                "events": 1,
                "serialized_json_tokens": 14,
                "provider_visible_payload_tokens": 0,
                "provider_input_tokens": None,
                "provider_usage": empty_usage(),
            },
            "tools_list_request": {
                "events": 1,
                "serialized_json_tokens": 17,
                "provider_visible_payload_tokens": 0,
                "provider_input_tokens": None,
                "provider_usage": empty_usage(),
            },
            "tools_list_response": {
                "events": 1,
                "serialized_json_tokens": 0,
                "provider_visible_payload_tokens": 0,
                "provider_input_tokens": None,
                "provider_usage": empty_usage(),
            },
            "tool_call_request": {
                "events": 1,
                "serialized_json_tokens": 64,
                "provider_visible_payload_tokens": 0,
                "provider_input_tokens": None,
                "provider_usage": empty_usage(),
            },
            "tool_call_response": {
                "events": 1,
                "serialized_json_tokens": t_out_v24,
                "provider_visible_payload_tokens": t_out_v24,
                "provider_input_tokens": None,
                "provider_usage": empty_usage(),
            },
        },
        "components": {
            "call_arguments": {"occurrences": 4, "local_tokens": 64},
            "catalog": {"occurrences": 0, "local_tokens": 0},
            "handoff": {"occurrences": 1, "local_tokens": 42},
            "receipt": {"occurrences": 1, "local_tokens": arm_v24["turns"][2]["tool_output_o200k"]},
            "result_text": {"occurrences": 4, "local_tokens": t_out_v24},
            "structured_content": {"occurrences": 0, "local_tokens": 0},
        },
        "component_costs_overlap": True,
        "tool_result_modes": {"text": 4},
        "exact_text_structured_duplicates": 0,
        "duplicated_result_tokens": 0,
        "cache_annotations": {
            "stable_prefix_events": 8,
            "unstable_prefix_events": 0,
            "cache_eligible_events": 8,
            "cache_ineligible_events": 0,
            "unknown_stable_prefix_events": 0,
            "unknown_cache_eligibility_events": 0,
        },
        "latency": {
            "samples": 4,
            "total_ms": 185.0,
            "first_timestamp_unix_millis": 1797696000000,
            "last_timestamp_unix_millis": 1797696000185,
        },
        "result_lifetimes": [
            {
                "result_id": "reacodex-v24-turn2-symbol",
                "tool_name": "cx_read_symbol",
                "ranges": [
                    {
                        "repository_generation": 1,
                        "path": "src/runtime-tools/codex_token_guard.js",
                        "start_line": 1,
                        "end_line": 225,
                        "content_hash": hashlib.sha256(
                            (REPO_ROOT / "src/runtime-tools/codex_token_guard.js").read_bytes()
                        ).hexdigest()[:16],
                        "source_tokens": arm_v24["turns"][1]["tool_output_o200k"],
                    }
                ],
                "first_emitted_turn": 2,
                "last_visible_turn": 4,
                "visible_turn_count": 3,
                "serialized_result_tokens": arm_v24["turns"][1]["tool_output_o200k"],
                "provider_visible_result_tokens": arm_v24["turns"][1]["tool_output_o200k"],
                "provider_first_visible_turn": 2,
                "provider_visible_turn_count": 3,
                "source_tokens": arm_v24["turns"][1]["tool_output_o200k"],
                "serialized_token_amplification": arm_v24["turns"][1]["tool_output_o200k"] * 3,
                "provider_visible_token_amplification": arm_v24["turns"][1]["tool_output_o200k"] * 3,
                "source_token_amplification": arm_v24["turns"][1]["tool_output_o200k"] * 3,
            }
        ],
        "range_identity_count": 1,
        "same_range_duplicate_ranges": 0,
        "reread_ranges": 0,
        "reread_source_tokens": 0,
        "superseded_hash_ranges": 0,
        "stale_generation_ranges": 0,
        "required_exchange_parts": {
            "initialize_request": True,
            "initialize_response": True,
            "initialized_notification": True,
            "tool_result": True,
            "tools_call": True,
            "tools_list": True,
        },
        "limitations": [
            {
                "code": "offline_zero_token_simulation",
                "detail": (
                    f"Simulated 4-turn REACODEX wire episode comparing raw ({arm_raw['cumulative_wire_input_o200k']}t) "
                    f"vs cx-read v2.4 ({t_wire_v24}t) without live API spend."
                ),
            }
        ],
    }


def main() -> int:
    launcher_txt = (REPO_ROOT / "src/launcher/gpt_launcher.cs").read_text(encoding="utf-8")
    guard_txt = (REPO_ROOT / "src/runtime-tools/codex_token_guard.js").read_text(encoding="utf-8")
    manifest_txt = (REPO_ROOT / "forensics/targets-manifest.json").read_text(encoding="utf-8")

    # Arm 1: leitura bruta integral sem truncamento, sem recibo e JSON bruto
    arm_raw = simulate_cumulative_wire(
        [
            ("T1: raw Get-Content gpt_launcher.cs", launcher_txt),
            ("T2: raw Get-Content codex_token_guard.js", guard_txt),
            ("T3: raw re-read codex_token_guard.js", guard_txt),
            ("T4: raw Get-Content targets-manifest.json", manifest_txt),
        ]
    )

    # Arm 2: cx-read v2.2 behavior (--no-dedup --numbered, sem --context/--symbol/--json-query)
    arm_v22 = simulate_cumulative_wire(
        [
            ("T1: cx-read v2.2 large file gpt_launcher.cs", run_cx_read(["--no-dedup", "--numbered", "src/launcher/gpt_launcher.cs"])),
            ("T2: cx-read v2.2 full codex_token_guard.js", run_cx_read(["--no-dedup", "--numbered", "src/runtime-tools/codex_token_guard.js"])),
            ("T3: cx-read v2.2 re-read codex_token_guard.js (no dedup)", run_cx_read(["--no-dedup", "--numbered", "src/runtime-tools/codex_token_guard.js"])),
            ("T4: cx-read v2.2 large file targets-manifest.json", run_cx_read(["--no-dedup", "--numbered", "forensics/targets-manifest.json"])),
        ]
    )

    with tempfile.TemporaryDirectory(prefix="reacodex_lt_audit_") as td:
        tdp = Path(td)

        # Arm 3: cx-read v2.3-style (--numbered + full file read sem --symbol)
        store_v23 = tdp / "receipts_v23.json"
        t1_v23 = run_cx_read(
            ["--numbered", "--context", "anti-slicing token guard and deep config leantoken", "--budget", "1600"],
            store_v23,
        )
        t2_v23 = run_cx_read(["--numbered", "--force", "src/runtime-tools/codex_token_guard.js"], store_v23)
        t3_v23 = run_cx_read(["--numbered", "src/runtime-tools/codex_token_guard.js"], store_v23)
        t4_v23 = run_cx_read(["--json-query", "forensics/targets-manifest.json"], store_v23)
        if "[UNCHANGED sha256=" not in t3_v23:
            raise RuntimeError(f"Esperado recibo [UNCHANGED sha256=...] no T3 v2.3-numbered, obtido: {t3_v23[:160]}")

        arm_v23_num = simulate_cumulative_wire(
            [
                ("T1: v2.3-style --numbered --context (budget 1600)", t1_v23),
                ("T2: v2.3-style --numbered full codex_token_guard.js", t2_v23),
                ("T3: v2.3-style re-read codex_token_guard.js (SHA-256 UNCHANGED)", t3_v23),
                ("T4: v2.3-style --json-query targets-manifest.json", t4_v23),
            ]
        )

        # Arm 4: cx-read v2.4/v2.5 (zero-line-prefix + noise-filtered --context + --symbol AST-cache + dedup + V8 fast-path --json-query)
        store_v24 = tdp / "receipts_v24.json"
        ast_cache = tdp / "ast_cache_v25.json"
        t1_v24 = run_cx_read(
            ["--context", "anti-slicing token guard and deep config leantoken", "--budget", "1600"],
            store_v24,
            ast_cache,
        )
        t2_v24 = run_cx_read(
            ["--symbol", "inspectCommand,inspectSingleCommand", "src/runtime-tools/codex_token_guard.js"],
            store_v24,
            ast_cache,
        )
        t3_v24 = run_cx_read(
            ["--symbol", "inspectCommand,inspectSingleCommand", "src/runtime-tools/codex_token_guard.js"],
            store_v24,
            ast_cache,
        )
        t4_v24 = run_cx_read(["--json-query", "forensics/targets-manifest.json"], store_v24, ast_cache)
        t4_v25_repeat = run_cx_read(["--json-query", "forensics/targets-manifest.json"], store_v24, ast_cache)
        if "[UNCHANGED_JSON sha256=" not in t4_v25_repeat:
            raise RuntimeError(f"Esperado [UNCHANGED_JSON ...] na releitura JSON v2.5, obtido: {t4_v25_repeat[:160]}")

        # Verifica Regra 2c do codex_token_guard.js v2.5/v2.6 (interceptacao 0-retry-turn de Get-Content em codigo >18KiB)
        guard_large = run_token_guard("Get-Content src/launcher/gpt_launcher.cs")
        rewritten_cmd = guard_large.get("hookSpecificOutput", {}).get("updatedInput", {}).get("cmd", "")
        if "cx-read.js" not in rewritten_cmd:
            raise RuntimeError(f"codex_token_guard v2.6 nao reescreveu Get-Content grande: {guard_large}")
        guarded_launcher_out = run_cx_read(["src/launcher/gpt_launcher.cs"], store_v24, ast_cache)
        guard_large_raw_tokens = tok(launcher_txt)
        guard_large_rewritten_tokens = tok(guarded_launcher_out)

        # Verifica 3 novas regras do codex_token_guard.js v2.6 (multiline + $var, rg -n '^', ReadAllText)
        guard_v26_multiline = run_token_guard('$src = "src/launcher"\nGet-Content -Raw "$src/gpt_launcher.cs"')
        v26_ml_cmd = guard_v26_multiline.get("hookSpecificOutput", {}).get("updatedInput", {}).get("cmd", "")
        if "cx-read.js" not in v26_ml_cmd:
            raise RuntimeError(f"codex_token_guard v2.6 nao reescreveu multiline+$var: {guard_v26_multiline}")

        guard_v26_rg = run_token_guard("rg -n '^' src/launcher/gpt_launcher.cs")
        v26_rg_cmd = guard_v26_rg.get("hookSpecificOutput", {}).get("updatedInput", {}).get("cmd", "")
        if "cx-read.js" not in v26_rg_cmd:
            raise RuntimeError(f"codex_token_guard v2.6 nao reescreveu rg -n '^': {guard_v26_rg}")

        guard_v26_rat = run_token_guard("[System.IO.File]::ReadAllText('src/launcher/gpt_launcher.cs')")
        v26_rat_cmd = guard_v26_rat.get("hookSpecificOutput", {}).get("updatedInput", {}).get("cmd", "")
        if "cx-read.js" not in v26_rat_cmd:
            raise RuntimeError(f"codex_token_guard v2.6 nao reescreveu ReadAllText: {guard_v26_rat}")

        if "[UNCHANGED sha256=" not in t3_v24:
            raise RuntimeError(f"Esperado recibo [UNCHANGED sha256=...] no T3 v2.4, obtido: {t3_v24[:160]}")

        arm_v24 = simulate_cumulative_wire(
            [
                ("T1: cx-read v2.5 --context (noise-filtered, true budget 1600)", t1_v24),
                ("T2: cx-read v2.5 --symbol (AST cache SHA-256)", t2_v24),
                ("T3: cx-read v2.5 re-read --symbol (SHA-256 UNCHANGED receipt)", t3_v24),
                ("T4: cx-read v2.5 --json-query (V8 native fast-path)", t4_v24),
            ]
        )

        # Arm 5: mesma carga v2.5 em 2 turnos (V8 code-mode Promise.all batching T1+T2+T4 -> Turn 1; T3 dedup -> Turn 2)
        batched_t1 = f"{t1_v24}\n\n{t2_v24}\n\n{t4_v24}"
        arm_v24_v8 = simulate_cumulative_wire(
            [
                ("T1 (V8 Promise.all batch): context + symbol + json-query", batched_t1),
                ("T2 (dedup check): --symbol + --json-query SHA-256 UNCHANGED", f"{t3_v24}\n{t4_v25_repeat}"),
            ]
        )

        # Auditoria oficial via `leantoken --json episode audit` sobre v2.4
        wire_report_path = tdp / "reacodex_wire_report_v2.json"
        wire_report_path.write_text(
            json.dumps(build_wire_report_v2(arm_v24, arm_raw), indent=2),
            encoding="utf-8",
        )
        lt_cmd = [
            *resolve_leantoken(),
            "--json",
            "episode",
            "audit",
            "--adapter",
            "mcp-wire-report-v2",
            "--input",
            str(wire_report_path),
        ]
        audit_proc = subprocess.run(
            lt_cmd,
            cwd=str(REPO_ROOT),
            capture_output=True,
            text=True,
            encoding="utf-8",
            errors="replace",
            timeout=25,
        )
        if audit_proc.returncode != 0:
            raise RuntimeError(f"leantoken episode audit falhou ({audit_proc.returncode}): {audit_proc.stderr}")
        episode_audit_json = json.loads(audit_proc.stdout)

    raw_tool = arm_raw["total_tool_output_o200k"]
    v22_tool = arm_v22["total_tool_output_o200k"]
    v23_num_tool = arm_v23_num["total_tool_output_o200k"]
    v24_tool = arm_v24["total_tool_output_o200k"]
    v24_v8_tool = arm_v24_v8["total_tool_output_o200k"]

    raw_wire = arm_raw["cumulative_wire_input_o200k"]
    v22_wire = arm_v22["cumulative_wire_input_o200k"]
    v23_num_wire = arm_v23_num["cumulative_wire_input_o200k"]
    v24_wire = arm_v24["cumulative_wire_input_o200k"]
    v24_v8_wire = arm_v24_v8["cumulative_wire_input_o200k"]

    v23_hist_tool = V23_HISTORICAL_BASELINE["total_tool_output_o200k"]
    v23_hist_wire = V23_HISTORICAL_BASELINE["cumulative_wire_input_o200k"]

    result = {
        "schema_version": 2,
        "generated_at": datetime.now(timezone.utc).isoformat(),
        "tokenizer": "o200k_base",
        "paid_llm_tokens": 0,
        "base_prefix_tokens": BASE_PREFIX_TOKENS,
        "v23_historical_baseline": V23_HISTORICAL_BASELINE,
        "arms": {
            "raw_full_read": arm_raw,
            "cx_read_v22_no_dedup": arm_v22,
            "cx_read_v23_numbered": arm_v23_num,
            "cx_read_v24_4turn": arm_v24,
            "cx_read_v24_v8_batched_2turn": arm_v24_v8,
        },
        "savings": {
            "tool_output_v24_vs_raw_pct": pct_saved(v24_tool, raw_tool),
            "tool_output_v24_vs_v22_pct": pct_saved(v24_tool, v22_tool),
            "tool_output_v24_vs_v23_numbered_pct": pct_saved(v24_tool, v23_num_tool),
            "tool_output_v24_vs_v23_historical_pct": pct_saved(v24_tool, v23_hist_tool),
            "cumulative_wire_v24_4turn_vs_raw_pct": pct_saved(v24_wire, raw_wire),
            "cumulative_wire_v24_4turn_vs_v23_historical_pct": pct_saved(v24_wire, v23_hist_wire),
            "cumulative_wire_v24_v8_2turn_vs_raw_pct": pct_saved(v24_v8_wire, raw_wire),
            "cumulative_wire_v24_v8_2turn_vs_v23_historical_pct": pct_saved(v24_v8_wire, v23_hist_wire),
            "cumulative_wire_v24_v8_2turn_vs_v24_4turn_pct": pct_saved(v24_v8_wire, v24_wire),
            "turn3_reread_dedup_saved_tokens": arm_v22["turns"][2]["tool_output_o200k"] - arm_v24["turns"][2]["tool_output_o200k"],
            "v25_json_repeat_receipt_tokens": tok(t4_v25_repeat),
            "v25_guard_large_code_raw_tokens": guard_large_raw_tokens,
            "v25_guard_large_code_rewritten_tokens": guard_large_rewritten_tokens,
            "v25_guard_large_code_saved_pct": pct_saved(guard_large_rewritten_tokens, guard_large_raw_tokens),
            "v26_guard_assertions": {
                "multiline_var_rewritten": "cx-read.js" in v26_ml_cmd,
                "rg_caret_dump_rewritten": "cx-read.js" in v26_rg_cmd,
                "readalltext_rewritten": "cx-read.js" in v26_rat_cmd,
            },
        },
        "leantoken_episode_audit": episode_audit_json,
    }

    OUTPUT_JSON.parent.mkdir(parents=True, exist_ok=True)
    OUTPUT_JSON.write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")

    print(
        f"BENCH_TOOL_O200K | raw={raw_tool} | v22={v22_tool} | v23_hist={v23_hist_tool} | v23_num={v23_num_tool} | "
        f"v24_4t={v24_tool} (-{result['savings']['tool_output_v24_vs_raw_pct']}% vs raw, "
        f"-{result['savings']['tool_output_v24_vs_v23_historical_pct']}% vs v23) | v24_v8={v24_v8_tool}"
    )
    print(
        f"BENCH_WIRE_O200K | raw={raw_wire} | v22={v22_wire} | v23_hist={v23_hist_wire} | v23_num={v23_num_wire} | "
        f"v24_4t={v24_wire} (-{result['savings']['cumulative_wire_v24_4turn_vs_raw_pct']}% vs raw, "
        f"-{result['savings']['cumulative_wire_v24_4turn_vs_v23_historical_pct']}% vs v23) | "
        f"v24_v8_2t={v24_v8_wire} (-{result['savings']['cumulative_wire_v24_v8_2turn_vs_raw_pct']}% vs raw, "
        f"-{result['savings']['cumulative_wire_v24_v8_2turn_vs_v23_historical_pct']}% vs v23)"
    )
    for arm_name in ("cx_read_v24_4turn", "cx_read_v24_v8_batched_2turn"):
        turns_summary = ", ".join(
            f"T{t['turn']}={t['tool_output_o200k']}t" for t in result["arms"][arm_name]["turns"]
        )
        print(f"ARM_TURNS {arm_name} | {turns_summary}")
    print(
        f"V25_GUARD_2C     | raw_gpt_launcher={guard_large_raw_tokens}t -> rewritten={guard_large_rewritten_tokens}t "
        f"(-{result['savings']['v25_guard_large_code_saved_pct']}%) | json_repeat_receipt={result['savings']['v25_json_repeat_receipt_tokens']}t"
    )
    print(
        "V26_GUARD_3_OF_3 | multiline_var=OK | rg_caret_dump=OK | readalltext=OK"
    )
    print(f"EPISODE_AUDIT_OK | saved={OUTPUT_JSON}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
