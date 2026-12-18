#!/usr/bin/env python3
"""
Auditor forense somente-leitura (0 tokens LLM pagos, zero segredos) para threads
reais do OpenAI Codex Desktop / CLI armazenadas em perfis isolados (`state_5.sqlite`
+ rollouts JSONL).

Invariantes de seguranca:
  - Abre `state_5.sqlite` estritamente em modo `file:<path>?mode=ro` (`uri=True`).
  - Jamais le `auth.json`, tokens OAuth/JWT ou variaveis de ambiente sensiveis.
  - Emite somente metricas agregadas, nomes de ferramentas e caminhos relativos/sanitizados.
"""

from __future__ import annotations

import argparse
import hashlib
import json
import re
import sqlite3
import sys
from collections import Counter
from datetime import datetime, timezone
from pathlib import Path
from typing import Any

REPO_ROOT = Path(__file__).resolve().parents[2]
DEFAULT_OUTPUT = REPO_ROOT / "forensics" / "benchmarks" / "threads_forensic_audit_report.json"

# Padroes forenses de vazamento observados nas 19 threads reais do conta2
RE_YIELD_CONTROL = re.compile(r"\byield_control\s*\(", re.IGNORECASE)
RE_WRITE_STDIN_EMPTY = re.compile(
    r"write_stdin\s*\(\s*\{[^}]*['\"]?chars['\"]?\s*:\s*(?:['\"]{2}|``)",
    re.IGNORECASE | re.DOTALL,
)
RE_CX_READ = re.compile(r"\bcx-read\.js\b", re.IGNORECASE)
RE_GET_CONTENT = re.compile(r"\b(?:Get-Content|gc)\b", re.IGNORECASE)
RE_READ_API = re.compile(r"\b(?:readFileSync|ReadAllText|ReadAllLines)\b", re.IGNORECASE)
RE_RG_DUMP = re.compile(r"\brg\b[^\n;]*-n[^\n;]*['\"]\^['\"]", re.IGNORECASE)
RE_LOAD_SLICE = re.compile(r"\bload\s*\([^)]*\)\s*(?:\?\.|\.)\s*slice\s*\(", re.IGNORECASE)
RE_EXEC_MAX_OUT = re.compile(r"max_output_tokens['\"]?\s*[:=]\s*(\d+)", re.IGNORECASE)
RE_WAIT_MAX_TOK = re.compile(r"max_tokens['\"]?\s*[:=]\s*(\d+)", re.IGNORECASE)
RE_BASE64_IMG = re.compile(r"data:image/[a-zA-Z0-9.+-]+;base64,[A-Za-z0-9+/=]+")
RE_TRUNCATED = re.compile(r"(?:Total output lines:|truncated|\[TRUNCATED\])", re.IGNORECASE)
RE_GUARD_HIT = re.compile(
    r"(?:codex_token_guard|\[UNCHANGED(?:_JSON)? sha256=|\[cx-read|anti-slicing|AUTO-REWRITE)",
    re.IGNORECASE,
)
RE_READ_FILE_PATH = re.compile(
    r"(?:Get-Content|cx-read\.js|readFileSync|ReadAllText|rg\s+-n\s+['\"]\^['\"])[^\n;]{0,180}?([A-Za-z0-9_.\-/\\]+\.(?:ts|tsx|js|jsx|mjs|cjs|css|scss|html|json|md|cs|py|ps1|toml|ya?ml|sql|sh))",
    re.IGNORECASE,
)


def sha256_file(path: Path) -> str:
    h = hashlib.sha256()
    with path.open("rb") as f:
        for chunk in iter(lambda: f.read(1024 * 1024), b""):
            h.update(chunk)
    return h.hexdigest()


def parse_iso_ts(raw: str | None) -> float | None:
    if not raw or not isinstance(raw, str):
        return None
    try:
        return datetime.fromisoformat(raw.replace("Z", "+00:00")).timestamp()
    except Exception:
        return None


def resolve_state_db(profile: str) -> Path:
    user_home = Path.home()
    if profile.lower() in ("conta1", "default_readonly"):
        raise ValueError("Auditoria bloqueada para Conta 1 por precaucao operacional; use um perfil isolado (ex.: conta2).")
    db = user_home / ".codex-profiles" / profile / "sqlite" / "state_5.sqlite"
    if not db.exists():
        raise FileNotFoundError(f"Banco SQLite do perfil '{profile}' nao encontrado: {db}")
    return db


def normalize_rel_file(raw_path: str) -> str:
    p = raw_path.strip().strip("'\"").replace("\\", "/")
    parts = [seg for seg in p.split("/") if seg and seg != "."]
    if len(parts) >= 2:
        return "/".join(parts[-2:])
    return parts[-1] if parts else p


def audit_rollout(rollout_path: Path) -> dict[str, Any]:
    result: dict[str, Any] = {
        "rollout_exists": rollout_path.exists(),
        "rollout_bytes": rollout_path.stat().st_size if rollout_path.exists() else 0,
        "api_turns": 0,
        "raw_tokens": 0,
        "input_tokens": 0,
        "cached_input_tokens": 0,
        "uncached_input_tokens": 0,
        "output_tokens": 0,
        "reasoning_output_tokens": 0,
        "effective_1x_tokens": 0.0,
        "cache_hit_pct": 0.0,
        "peak_turn_input_tokens": 0,
        "turns_over_62k": 0,
        "ttl_cliffs_over_5min": 0,
        "ttl_cliff_uncached_tokens": 0,
        "exec_calls": 0,
        "wait_calls": 0,
        "yield_control_calls": 0,
        "write_stdin_empty_calls": 0,
        "polling_wire_tokens": 0,
        "raw_read_calls": 0,
        "raw_read_breakdown": {
            "get_content": 0,
            "read_api": 0,
            "rg_caret_dump": 0,
        },
        "cx_read_calls": 0,
        "read_bypass_rate_pct": 0.0,
        "ram_slice_calls": 0,
        "header_override_gt_4500_calls": 0,
        "pretooluse_hits": 0,
        "compactions": 0,
        "truncations": 0,
        "base64_images": 0,
        "base64_image_bytes": 0,
        "top_reread_files": [],
    }
    if not rollout_path.exists():
        return result

    prev_total_tokens = -1
    prev_turn_ts: float | None = None
    pending_polling_turn = False
    file_read_counts: Counter[str] = Counter()

    with rollout_path.open("r", encoding="utf-8", errors="replace") as f:
        for line in f:
            line = line.strip()
            if not line:
                continue
            try:
                obj = json.loads(line)
            except Exception:
                continue

            ev_type = obj.get("type", "")
            ev_ts = parse_iso_ts(obj.get("timestamp"))
            payload = obj.get("payload")

            if ev_type == "compacted":
                result["compactions"] += 1
                continue

            if not isinstance(payload, dict):
                continue

            p_type = payload.get("type", "")

            if ev_type == "event_msg" and p_type == "token_count":
                info = payload.get("info")
                if not isinstance(info, dict):
                    continue
                total_u = info.get("total_token_usage") or {}
                last_u = info.get("last_token_usage") or {}
                tot = int(total_u.get("total_tokens") or 0)
                if tot <= prev_total_tokens:
                    continue
                prev_total_tokens = tot
                result["api_turns"] += 1

                result["raw_tokens"] = tot
                result["input_tokens"] = int(total_u.get("input_tokens") or 0)
                result["cached_input_tokens"] = int(total_u.get("cached_input_tokens") or 0)
                result["output_tokens"] = int(total_u.get("output_tokens") or 0)
                result["reasoning_output_tokens"] = int(total_u.get("reasoning_output_tokens") or 0)

                last_in = int(last_u.get("input_tokens") or 0)
                last_cached = int(last_u.get("cached_input_tokens") or 0)
                last_tot = int(last_u.get("total_tokens") or (last_in + int(last_u.get("output_tokens") or 0)))

                if last_in > result["peak_turn_input_tokens"]:
                    result["peak_turn_input_tokens"] = last_in
                if last_in > 62000:
                    result["turns_over_62k"] += 1

                if pending_polling_turn:
                    result["polling_wire_tokens"] += last_tot
                    pending_polling_turn = False

                if prev_turn_ts is not None and ev_ts is not None:
                    gap_s = ev_ts - prev_turn_ts
                    if gap_s > 300.0 and last_in >= 10000:
                        hit_ratio = (last_cached / last_in) if last_in > 0 else 1.0
                        if hit_ratio < 0.10:
                            result["ttl_cliffs_over_5min"] += 1
                            result["ttl_cliff_uncached_tokens"] += max(0, last_in - last_cached)
                if ev_ts is not None:
                    prev_turn_ts = ev_ts
                continue

            if ev_type == "response_item" and p_type in ("custom_tool_call", "function_call"):
                name = str(payload.get("name") or "")
                body = str(payload.get("input") or payload.get("arguments") or "")

                if name == "exec":
                    result["exec_calls"] += 1
                    yc = len(RE_YIELD_CONTROL.findall(body))
                    if yc:
                        result["yield_control_calls"] += yc
                        pending_polling_turn = True
                    ws = len(RE_WRITE_STDIN_EMPTY.findall(body))
                    if ws:
                        result["write_stdin_empty_calls"] += ws
                        pending_polling_turn = True
                    cxr = len(RE_CX_READ.findall(body))
                    if cxr:
                        result["cx_read_calls"] += cxr
                    gc_cnt = len(RE_GET_CONTENT.findall(body))
                    api_cnt = len(RE_READ_API.findall(body))
                    rg_cnt = len(RE_RG_DUMP.findall(body))
                    result["raw_read_breakdown"]["get_content"] += gc_cnt
                    result["raw_read_breakdown"]["read_api"] += api_cnt
                    result["raw_read_breakdown"]["rg_caret_dump"] += rg_cnt
                    result["raw_read_calls"] += gc_cnt + api_cnt + rg_cnt

                    if RE_LOAD_SLICE.search(body):
                        result["ram_slice_calls"] += len(RE_LOAD_SLICE.findall(body))
                    for m in RE_EXEC_MAX_OUT.finditer(body):
                        if int(m.group(1)) > 4500:
                            result["header_override_gt_4500_calls"] += 1
                    for m in RE_READ_FILE_PATH.finditer(body):
                        file_read_counts[normalize_rel_file(m.group(1))] += 1

                elif name == "wait":
                    result["wait_calls"] += 1
                    pending_polling_turn = True
                    for m in RE_WAIT_MAX_TOK.finditer(body):
                        if int(m.group(1)) > 4500:
                            result["header_override_gt_4500_calls"] += 1

                elif name == "write_stdin":
                    if RE_WRITE_STDIN_EMPTY.search("write_stdin(" + body + ")") or '"chars":""' in body.replace(" ", ""):
                        result["write_stdin_empty_calls"] += 1
                        pending_polling_turn = True

                elif name in ("exec_command", "shell", "shell_command", "powershell"):
                    if RE_CX_READ.search(body):
                        result["cx_read_calls"] += 1
                    gc_cnt = len(RE_GET_CONTENT.findall(body))
                    api_cnt = len(RE_READ_API.findall(body))
                    rg_cnt = len(RE_RG_DUMP.findall(body))
                    result["raw_read_breakdown"]["get_content"] += gc_cnt
                    result["raw_read_breakdown"]["read_api"] += api_cnt
                    result["raw_read_breakdown"]["rg_caret_dump"] += rg_cnt
                    result["raw_read_calls"] += gc_cnt + api_cnt + rg_cnt
                    for m in RE_READ_FILE_PATH.finditer(body):
                        file_read_counts[normalize_rel_file(m.group(1))] += 1
                continue

            if ev_type == "response_item" and p_type in ("custom_tool_call_output", "function_call_output", "message"):
                raw_out = payload.get("output") if p_type != "message" else payload.get("content")
                if not isinstance(raw_out, str):
                    raw_out = json.dumps(raw_out, ensure_ascii=False)
                if "data:image/" in raw_out:
                    imgs = RE_BASE64_IMG.findall(raw_out)
                    result["base64_images"] += len(imgs)
                    result["base64_image_bytes"] += sum(len(x) for x in imgs)
                if p_type != "message":
                    if RE_TRUNCATED.search(raw_out):
                        result["truncations"] += 1
                    if RE_GUARD_HIT.search(raw_out):
                        result["pretooluse_hits"] += 1

    uncached = max(0, result["input_tokens"] - result["cached_input_tokens"])
    result["uncached_input_tokens"] = uncached
    result["effective_1x_tokens"] = round(
        uncached + 0.1 * result["cached_input_tokens"] + result["output_tokens"], 1
    )
    if result["input_tokens"] > 0:
        result["cache_hit_pct"] = round((result["cached_input_tokens"] / result["input_tokens"]) * 100.0, 2)

    total_reads = result["raw_read_calls"] + result["cx_read_calls"]
    if total_reads > 0:
        result["read_bypass_rate_pct"] = round((result["raw_read_calls"] / total_reads) * 100.0, 2)

    result["top_reread_files"] = [
        {"file": fname, "reads": cnt}
        for fname, cnt in file_read_counts.most_common(5)
        if cnt >= 2
    ]
    return result


def main() -> int:
    parser = argparse.ArgumentParser(
        description="Auditor forense somente-leitura (0 tokens pagos) para threads Codex em perfis isolados."
    )
    parser.add_argument("--profile", default="conta2", help="Nome do perfil isolado em ~/.codex-profiles (padrao: conta2)")
    parser.add_argument("--last", type=int, default=20, help="Quantidade de threads mais recentes se --threads nao for informado")
    parser.add_argument("--threads", default="", help="Lista separada por virgulas de thread IDs especificos")
    parser.add_argument("--output", default=str(DEFAULT_OUTPUT), help="Arquivo JSON de saida sanitizado")
    args = parser.parse_args()

    db_path = resolve_state_db(args.profile)
    db_sha = sha256_file(db_path)

    conn = sqlite3.connect(f"file:{db_path}?mode=ro", uri=True)
    conn.row_factory = sqlite3.Row
    try:
        spawn_edges = 0
        try:
            spawn_edges = int(conn.execute("SELECT COUNT(*) FROM thread_spawn_edges").fetchone()[0])
        except Exception:
            spawn_edges = 0

        if args.threads.strip():
            wanted = [t.strip() for t in args.threads.split(",") if t.strip()]
            placeholders = ",".join("?" for _ in wanted)
            rows = conn.execute(
                f"SELECT id, title, rollout_path, tokens_used, created_at, updated_at, model, reasoning_effort, cli_version "
                f"FROM threads WHERE id IN ({placeholders})",
                wanted,
            ).fetchall()
            row_map = {r["id"]: r for r in rows}
            ordered_rows = [row_map[tid] for tid in wanted if tid in row_map]
        else:
            ordered_rows = conn.execute(
                "SELECT id, title, rollout_path, tokens_used, created_at, updated_at, model, reasoning_effort, cli_version "
                "FROM threads ORDER BY updated_at DESC LIMIT ?",
                (max(1, args.last),),
            ).fetchall()
    finally:
        conn.close()

    audited_threads: list[dict[str, Any]] = []
    global_rereads: Counter[str] = Counter()

    for r in ordered_rows:
        rp = Path(r["rollout_path"]) if r["rollout_path"] else Path("")
        metrics = audit_rollout(rp)
        for item in metrics["top_reread_files"]:
            global_rereads[item["file"]] += item["reads"]

        audited_threads.append(
            {
                "id": r["id"],
                "title": (r["title"] or "")[:120],
                "model": r["model"],
                "reasoning_effort": r["reasoning_effort"],
                "cli_version": r["cli_version"],
                "sqlite_tokens_used": int(r["tokens_used"] or 0),
                "created_at": r["created_at"],
                "updated_at": r["updated_at"],
                "metrics": metrics,
            }
        )

    agg_raw = sum(t["metrics"]["raw_tokens"] for t in audited_threads)
    agg_in = sum(t["metrics"]["input_tokens"] for t in audited_threads)
    agg_cached = sum(t["metrics"]["cached_input_tokens"] for t in audited_threads)
    agg_uncached = sum(t["metrics"]["uncached_input_tokens"] for t in audited_threads)
    agg_out = sum(t["metrics"]["output_tokens"] for t in audited_threads)
    agg_cot = sum(t["metrics"]["reasoning_output_tokens"] for t in audited_threads)
    agg_eff = round(sum(t["metrics"]["effective_1x_tokens"] for t in audited_threads), 1)
    agg_raw_reads = sum(t["metrics"]["raw_read_calls"] for t in audited_threads)
    agg_cx_reads = sum(t["metrics"]["cx_read_calls"] for t in audited_threads)
    agg_total_reads = agg_raw_reads + agg_cx_reads
    agg_b64_bytes = sum(t["metrics"]["base64_image_bytes"] for t in audited_threads)

    summary = {
        "threads_audited": len(audited_threads),
        "thread_spawn_edges": spawn_edges,
        "total_rollout_mb": round(sum(t["metrics"]["rollout_bytes"] for t in audited_threads) / (1024 * 1024), 2),
        "total_api_turns": sum(t["metrics"]["api_turns"] for t in audited_threads),
        "total_raw_tokens": agg_raw,
        "total_input_tokens": agg_in,
        "total_cached_input_tokens": agg_cached,
        "total_uncached_input_tokens": agg_uncached,
        "total_output_tokens": agg_out,
        "total_reasoning_output_tokens": agg_cot,
        "total_effective_1x_tokens": agg_eff,
        "aggregate_cache_hit_pct": round((agg_cached / agg_in) * 100.0, 2) if agg_in > 0 else 0.0,
        "peak_turn_input_tokens": max((t["metrics"]["peak_turn_input_tokens"] for t in audited_threads), default=0),
        "total_turns_over_62k": sum(t["metrics"]["turns_over_62k"] for t in audited_threads),
        "total_ttl_cliffs_over_5min": sum(t["metrics"]["ttl_cliffs_over_5min"] for t in audited_threads),
        "total_ttl_cliff_uncached_tokens": sum(t["metrics"]["ttl_cliff_uncached_tokens"] for t in audited_threads),
        "total_exec_calls": sum(t["metrics"]["exec_calls"] for t in audited_threads),
        "total_wait_calls": sum(t["metrics"]["wait_calls"] for t in audited_threads),
        "total_yield_control_calls": sum(t["metrics"]["yield_control_calls"] for t in audited_threads),
        "total_write_stdin_empty_calls": sum(t["metrics"]["write_stdin_empty_calls"] for t in audited_threads),
        "total_polling_wire_tokens": sum(t["metrics"]["polling_wire_tokens"] for t in audited_threads),
        "total_raw_read_calls": agg_raw_reads,
        "total_cx_read_calls": agg_cx_reads,
        "aggregate_read_bypass_rate_pct": round((agg_raw_reads / agg_total_reads) * 100.0, 2) if agg_total_reads > 0 else 0.0,
        "total_rg_caret_dumps": sum(t["metrics"]["raw_read_breakdown"]["rg_caret_dump"] for t in audited_threads),
        "total_read_api_dumps": sum(t["metrics"]["raw_read_breakdown"]["read_api"] for t in audited_threads),
        "total_ram_slice_calls": sum(t["metrics"]["ram_slice_calls"] for t in audited_threads),
        "total_header_override_gt_4500_calls": sum(t["metrics"]["header_override_gt_4500_calls"] for t in audited_threads),
        "total_pretooluse_hits": sum(t["metrics"]["pretooluse_hits"] for t in audited_threads),
        "total_compactions": sum(t["metrics"]["compactions"] for t in audited_threads),
        "total_truncations": sum(t["metrics"]["truncations"] for t in audited_threads),
        "total_base64_images": sum(t["metrics"]["base64_images"] for t in audited_threads),
        "total_base64_mb": round(agg_b64_bytes / (1024 * 1024), 2),
        "top_reread_files": [{"file": k, "reads": v} for k, v in global_rereads.most_common(10)],
    }

    report = {
        "schema_version": 1,
        "generated_at": datetime.now(timezone.utc).isoformat(),
        "paid_llm_tokens": 0,
        "mode": "sqlite_readonly_uri",
        "profile": args.profile,
        "state_db_sha256": db_sha,
        "summary": summary,
        "threads": audited_threads,
    }

    out_path = Path(args.output)
    out_path.parent.mkdir(parents=True, exist_ok=True)
    out_path.write_text(json.dumps(report, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")

    print(
        f"THREADS_AUDIT_OK | profile={args.profile} | threads={summary['threads_audited']} | "
        f"raw={summary['total_raw_tokens']:,} | eff1x={summary['total_effective_1x_tokens']:,.1f} | "
        f"cache={summary['aggregate_cache_hit_pct']}% | turns={summary['total_api_turns']} | "
        f"polling_wire={summary['total_polling_wire_tokens']:,} | bypass={summary['aggregate_read_bypass_rate_pct']}% "
        f"({agg_raw_reads} raw vs {agg_cx_reads} cx-read) | imgs={summary['total_base64_images']} ({summary['total_base64_mb']} MB) | "
        f"peak_in={summary['peak_turn_input_tokens']:,} | saved={out_path}"
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
