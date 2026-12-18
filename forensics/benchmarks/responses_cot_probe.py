#!/usr/bin/env python3
"""
Harness comparativo para a OpenAI Responses API (/v1/responses SSE) a 0 tokens pagos:
  - Valida `internalcot note --no-pace --receipt` (offline);
  - Compara 2 arquiteturas reais de streaming SSE sobre servidor mock local 127.0.0.1:0:
    (1) `internalcot_2round_tool`: fluxo original `internalcot observe` (2 rodadas HTTP,
        schema JSON de tool + instrucao longa + scratchpad em prosa no round 1 -> resposta final no round 2);
    (2) `single_pass_cod_stream`: 1 rodada HTTP SSE (0 tool schemas, instrucao Chain-of-Draft <=35t,
        `<draft>...</draft>` compacto separado em streaming real para stderr enquanto resposta final vai para stdout).
  - Modo `--live`: opt-in explicito do usuario usando a variavel de ambiente ja presente na sessao,
    sem jamais ler, imprimir ou gravar chaves em disco ou logs.
"""

from __future__ import annotations

import argparse
import http.client
import http.server
import json
import os
import shutil
import socketserver
import subprocess
import sys
import threading
from datetime import datetime, timezone
from pathlib import Path

import tiktoken

REPO_ROOT = Path(__file__).resolve().parents[2]
INTERNALCOT_CMD = Path(r"D:\DESENVOLVIMENTO\npm-global\internalcot.cmd")
OUTPUT_JSON = REPO_ROOT / "forensics" / "benchmarks" / "internalcot_probe_results.json"
ENC = tiktoken.get_encoding("o200k_base")

SINGLE_PASS_COD_INSTRUCTIONS = (
    "Think in <draft>...</draft> using symbolic math steps (<=5 words/step), "
    "verify, then output only the final answer."
)
SINGLE_PASS_COD_STREAM_CHUNKS = [
    "<dra",
    "ft>17*20=340; ",
    "17*3=51; 340+51=391; ",
    "391/17=23 ok</dr",
    "aft>\n3",
    "91",
]


def tok(text: str) -> int:
    return len(ENC.encode(text))


def pct_saved(new_val: int, ref_val: int) -> float:
    if ref_val <= 0:
        return 0.0
    return round((1.0 - (new_val / ref_val)) * 100.0, 2)


def resolve_internalcot() -> str:
    if INTERNALCOT_CMD.exists():
        return str(INTERNALCOT_CMD)
    found = shutil.which("internalcot")
    if found:
        return found
    raise FileNotFoundError("internalcot nao encontrado; instale com npm install -g internalcot@0.2.3")


class MockResponsesState:
    def __init__(self) -> None:
        self.internalcot_requests: list[dict] = []
        self.cod_requests: list[dict] = []


def make_handler(state: MockResponsesState):
    class ResponsesMockHandler(http.server.BaseHTTPRequestHandler):
        protocol_version = "HTTP/1.1"

        def log_message(self, format: str, *args) -> None:  # noqa: A002
            return

        def _send_sse(self, events: list[tuple[str, dict]]) -> None:
            chunks = []
            for ev_name, payload in events:
                chunks.append(f"event: {ev_name}\ndata: {json.dumps(payload, separators=(',', ':'))}\n\n")
            body = "".join(chunks).encode("utf-8")
            self.send_response(200)
            self.send_header("Content-Type", "text/event-stream; charset=utf-8")
            self.send_header("Cache-Control", "no-cache")
            self.send_header("Content-Length", str(len(body)))
            self.send_header("Connection", "close")
            self.end_headers()
            self.wfile.write(body)
            self.wfile.flush()

        def do_POST(self) -> None:  # noqa: N802
            length = int(self.headers.get("Content-Length", "0"))
            raw = self.rfile.read(length).decode("utf-8", errors="replace")
            req_json = json.loads(raw) if raw.strip() else {}
            model = str(req_json.get("model") or "gpt-5.6-sol")
            tools = req_json.get("tools") or []

            # Rota B: Single-Pass Chain-of-Draft SSE (0 tool schemas, 1 rodada HTTP)
            if not tools and not req_json.get("previous_response_id"):
                state.cod_requests.append(req_json)
                full_text = "".join(SINGLE_PASS_COD_STREAM_CHUNKS)
                msg_item = {
                    "id": "msg_cod_01",
                    "type": "message",
                    "status": "completed",
                    "role": "assistant",
                    "content": [{"type": "output_text", "annotations": [], "text": full_text}],
                }
                events: list[tuple[str, dict]] = [
                    (
                        "response.created",
                        {
                            "type": "response.created",
                            "sequence_number": 0,
                            "response": {
                                "id": "resp_cod_01",
                                "object": "response",
                                "created_at": 1797696010,
                                "status": "in_progress",
                                "model": model,
                                "output": [],
                            },
                        },
                    ),
                    (
                        "response.output_item.added",
                        {
                            "type": "response.output_item.added",
                            "sequence_number": 1,
                            "output_index": 0,
                            "item": {
                                "id": "msg_cod_01",
                                "type": "message",
                                "status": "in_progress",
                                "role": "assistant",
                                "content": [],
                            },
                        },
                    ),
                    (
                        "response.content_part.added",
                        {
                            "type": "response.content_part.added",
                            "sequence_number": 2,
                            "item_id": "msg_cod_01",
                            "output_index": 0,
                            "content_index": 0,
                            "part": {"type": "output_text", "annotations": [], "text": ""},
                        },
                    ),
                ]
                seq = 3
                for chunk in SINGLE_PASS_COD_STREAM_CHUNKS:
                    events.append(
                        (
                            "response.output_text.delta",
                            {
                                "type": "response.output_text.delta",
                                "sequence_number": seq,
                                "item_id": "msg_cod_01",
                                "output_index": 0,
                                "content_index": 0,
                                "delta": chunk,
                            },
                        )
                    )
                    seq += 1
                events.extend(
                    [
                        (
                            "response.output_text.done",
                            {
                                "type": "response.output_text.done",
                                "sequence_number": seq,
                                "item_id": "msg_cod_01",
                                "output_index": 0,
                                "content_index": 0,
                                "text": full_text,
                            },
                        ),
                        (
                            "response.content_part.done",
                            {
                                "type": "response.content_part.done",
                                "sequence_number": seq + 1,
                                "item_id": "msg_cod_01",
                                "output_index": 0,
                                "content_index": 0,
                                "part": {"type": "output_text", "annotations": [], "text": full_text},
                            },
                        ),
                        (
                            "response.output_item.done",
                            {
                                "type": "response.output_item.done",
                                "sequence_number": seq + 2,
                                "output_index": 0,
                                "item": msg_item,
                            },
                        ),
                        (
                            "response.completed",
                            {
                                "type": "response.completed",
                                "sequence_number": seq + 3,
                                "response": {
                                    "id": "resp_cod_01",
                                    "object": "response",
                                    "created_at": 1797696010,
                                    "status": "completed",
                                    "model": model,
                                    "output": [msg_item],
                                    "output_text": full_text,
                                },
                            },
                        ),
                    ]
                )
                self._send_sse(events)
                return

            # Rota A: internalcot observe (2 rodadas HTTP + function_call)
            state.internalcot_requests.append(req_json)
            has_prev = bool(req_json.get("previous_response_id"))

            if not has_prev:
                thoughts_args = json.dumps(
                    {
                        "thoughts": (
                            "Problema: calcular 17 * 23 e retornar apenas o produto. "
                            "Derivacao: 17 * 20 = 340; 17 * 3 = 51; 340 + 51 = 391. "
                            "Verificacao: 391 / 17 = 23 exato."
                        )
                    },
                    ensure_ascii=False,
                )
                fc_item = {
                    "id": "fc_mock_01",
                    "type": "function_call",
                    "status": "completed",
                    "call_id": "call_mock_01",
                    "name": "internalcot",
                    "arguments": thoughts_args,
                }
                events = [
                    (
                        "response.created",
                        {
                            "type": "response.created",
                            "sequence_number": 0,
                            "response": {
                                "id": "resp_mock_01",
                                "object": "response",
                                "created_at": 1797696000,
                                "status": "in_progress",
                                "model": model,
                                "output": [],
                            },
                        },
                    ),
                    (
                        "response.output_item.added",
                        {
                            "type": "response.output_item.added",
                            "sequence_number": 1,
                            "output_index": 0,
                            "item": {
                                "id": "fc_mock_01",
                                "type": "function_call",
                                "status": "in_progress",
                                "call_id": "call_mock_01",
                                "name": "internalcot",
                                "arguments": "",
                            },
                        },
                    ),
                    (
                        "response.function_call_arguments.delta",
                        {
                            "type": "response.function_call_arguments.delta",
                            "sequence_number": 2,
                            "item_id": "fc_mock_01",
                            "output_index": 0,
                            "delta": thoughts_args,
                        },
                    ),
                    (
                        "response.function_call_arguments.done",
                        {
                            "type": "response.function_call_arguments.done",
                            "sequence_number": 3,
                            "item_id": "fc_mock_01",
                            "output_index": 0,
                            "arguments": thoughts_args,
                        },
                    ),
                    (
                        "response.output_item.done",
                        {
                            "type": "response.output_item.done",
                            "sequence_number": 4,
                            "output_index": 0,
                            "item": fc_item,
                        },
                    ),
                    (
                        "response.completed",
                        {
                            "type": "response.completed",
                            "sequence_number": 5,
                            "response": {
                                "id": "resp_mock_01",
                                "object": "response",
                                "created_at": 1797696000,
                                "status": "completed",
                                "model": model,
                                "output": [fc_item],
                                "output_text": "",
                            },
                        },
                    ),
                ]
                self._send_sse(events)
            else:
                answer = "391"
                msg_item = {
                    "id": "msg_mock_02",
                    "type": "message",
                    "status": "completed",
                    "role": "assistant",
                    "content": [{"type": "output_text", "annotations": [], "text": answer}],
                }
                events = [
                    (
                        "response.created",
                        {
                            "type": "response.created",
                            "sequence_number": 0,
                            "response": {
                                "id": "resp_mock_02",
                                "object": "response",
                                "created_at": 1797696001,
                                "status": "in_progress",
                                "model": model,
                                "output": [],
                            },
                        },
                    ),
                    (
                        "response.output_item.added",
                        {
                            "type": "response.output_item.added",
                            "sequence_number": 1,
                            "output_index": 0,
                            "item": {
                                "id": "msg_mock_02",
                                "type": "message",
                                "status": "in_progress",
                                "role": "assistant",
                                "content": [],
                            },
                        },
                    ),
                    (
                        "response.content_part.added",
                        {
                            "type": "response.content_part.added",
                            "sequence_number": 2,
                            "item_id": "msg_mock_02",
                            "output_index": 0,
                            "content_index": 0,
                            "part": {"type": "output_text", "annotations": [], "text": ""},
                        },
                    ),
                    (
                        "response.output_text.delta",
                        {
                            "type": "response.output_text.delta",
                            "sequence_number": 3,
                            "item_id": "msg_mock_02",
                            "output_index": 0,
                            "content_index": 0,
                            "delta": answer,
                        },
                    ),
                    (
                        "response.output_text.done",
                        {
                            "type": "response.output_text.done",
                            "sequence_number": 4,
                            "item_id": "msg_mock_02",
                            "output_index": 0,
                            "content_index": 0,
                            "text": answer,
                        },
                    ),
                    (
                        "response.content_part.done",
                        {
                            "type": "response.content_part.done",
                            "sequence_number": 5,
                            "item_id": "msg_mock_02",
                            "output_index": 0,
                            "content_index": 0,
                            "part": {"type": "output_text", "annotations": [], "text": answer},
                        },
                    ),
                    (
                        "response.output_item.done",
                        {
                            "type": "response.output_item.done",
                            "sequence_number": 6,
                            "output_index": 0,
                            "item": msg_item,
                        },
                    ),
                    (
                        "response.completed",
                        {
                            "type": "response.completed",
                            "sequence_number": 7,
                            "response": {
                                "id": "resp_mock_02",
                                "object": "response",
                                "created_at": 1797696001,
                                "status": "completed",
                                "model": model,
                                "output": [msg_item],
                                "output_text": answer,
                            },
                        },
                    ),
                ]
                self._send_sse(events)

    return ResponsesMockHandler


class ThreadedServer(socketserver.ThreadingMixIn, http.server.HTTPServer):
    daemon_threads = True


class DraftStreamDemuxer:
    """Demuxer stateful para separar `<draft>...</draft>` (stderr) da resposta final (stdout) em streaming SSE."""

    OPEN_TAG = "<draft>"
    CLOSE_TAG = "</draft>"

    def __init__(self) -> None:
        self._buf = ""
        self._in_draft = False
        self.stderr_parts: list[str] = []
        self.stdout_parts: list[str] = []

    def feed(self, delta: str) -> None:
        self._buf += delta
        while True:
            if not self._in_draft:
                idx = self._buf.find(self.OPEN_TAG)
                if idx != -1:
                    if idx > 0:
                        self.stdout_parts.append(self._buf[:idx])
                    self._buf = self._buf[idx + len(self.OPEN_TAG) :]
                    self._in_draft = True
                    continue
                keep = len(self.OPEN_TAG) - 1
                if len(self._buf) > keep:
                    self.stdout_parts.append(self._buf[:-keep])
                    self._buf = self._buf[-keep:]
                break
            else:
                idx = self._buf.find(self.CLOSE_TAG)
                if idx != -1:
                    if idx > 0:
                        self.stderr_parts.append(self._buf[:idx])
                    self._buf = self._buf[idx + len(self.CLOSE_TAG) :]
                    self._in_draft = False
                    continue
                keep = len(self.CLOSE_TAG) - 1
                if len(self._buf) > keep:
                    self.stderr_parts.append(self._buf[:-keep])
                    self._buf = self._buf[-keep:]
                break

    def finish(self) -> tuple[str, str]:
        if self._buf:
            if self._in_draft:
                self.stderr_parts.append(self._buf)
            else:
                self.stdout_parts.append(self._buf)
            self._buf = ""
        return "".join(self.stdout_parts).strip(), "".join(self.stderr_parts).strip()


def run_single_pass_cod_stream(port: int, model: str, prompt: str) -> dict:
    payload = {
        "model": model,
        "instructions": SINGLE_PASS_COD_INSTRUCTIONS,
        "input": prompt,
        "stream": True,
    }
    body = json.dumps(payload, separators=(",", ":")).encode("utf-8")
    conn = http.client.HTTPConnection("127.0.0.1", port, timeout=15)
    conn.request(
        "POST",
        "/v1/responses",
        body=body,
        headers={
            "Content-Type": "application/json",
            "Authorization": "Bearer sk-local-mock-127-only",
        },
    )
    resp = conn.getresponse()
    if resp.status != 200:
        raise RuntimeError(f"Single-pass CoD mock retornou HTTP {resp.status}")

    demux = DraftStreamDemuxer()
    delta_events = 0
    raw_stream_text = ""
    current_event = None
    for raw_line in resp:
        line = raw_line.decode("utf-8", errors="replace").rstrip("\r\n")
        if line.startswith("event:"):
            current_event = line.split(":", 1)[1].strip()
        elif line.startswith("data:"):
            data_str = line.split(":", 1)[1].strip()
            if not data_str or data_str == "[DONE]":
                continue
            ev = json.loads(data_str)
            if current_event == "response.output_text.delta" or ev.get("type") == "response.output_text.delta":
                delta = str(ev.get("delta") or "")
                delta_events += 1
                raw_stream_text += delta
                demux.feed(delta)
    conn.close()
    stdout_answer, stderr_draft = demux.finish()
    return {
        "stdout_answer": stdout_answer,
        "stderr_draft": stderr_draft,
        "raw_stream_text": raw_stream_text,
        "delta_events": delta_events,
    }


def main() -> int:
    parser = argparse.ArgumentParser(description="Probe comparativo /v1/responses SSE: internalcot vs Single-Pass CoD.")
    parser.add_argument("--live", action="store_true", help="Usa a API real configurada na sessao (opt-in explicito).")
    parser.add_argument("--model", default="gpt-5.6-sol", help="Modelo para o benchmark SSE.")
    parser.add_argument("--prompt", default="Work out 17 * 23, then give only the product.")
    args = parser.parse_args()

    ic_bin = resolve_internalcot()

    # 1. Valida modo offline `internalcot note --no-pace --receipt`
    note_proc = subprocess.run(
        [ic_bin, "note", "--no-pace", "--receipt", "Check equality case before drafting."],
        cwd=str(REPO_ROOT),
        capture_output=True,
        text=True,
        encoding="utf-8",
        errors="replace",
        timeout=20,
    )
    if note_proc.returncode != 0:
        raise RuntimeError(f"internalcot note falhou ({note_proc.returncode}): {note_proc.stderr}")
    note_receipt = json.loads(note_proc.stdout.strip())

    # 2. Modo --live (opt-in explicito)
    if args.live:
        obs_proc = subprocess.run(
            [ic_bin, "observe", "--model", args.model, args.prompt],
            cwd=str(REPO_ROOT),
            capture_output=True,
            text=True,
            encoding="utf-8",
            errors="replace",
            timeout=90,
        )
        print(f"INTERNALCOT_LIVE | rc={obs_proc.returncode} | stdout_tok={tok(obs_proc.stdout)} | stderr_tok={tok(obs_proc.stderr)}")
        return obs_proc.returncode

    # 3. Modo offline (0 tokens pagos): roda Arm 1 (internalcot 2-round) e Arm 2 (Single-Pass CoD 1-round)
    state = MockResponsesState()
    server = ThreadedServer(("127.0.0.1", 0), make_handler(state))
    port = server.server_address[1]
    t = threading.Thread(target=server.serve_forever, daemon=True)
    t.start()

    try:
        child_env = os.environ.copy()
        child_env["OPENAI_BASE_URL"] = f"http://127.0.0.1:{port}/v1"
        child_env["OPENAI_API_KEY"] = "sk-local-mock-127-only"
        obs_proc = subprocess.run(
            [ic_bin, "observe", "--model", args.model, args.prompt],
            cwd=str(REPO_ROOT),
            env=child_env,
            capture_output=True,
            text=True,
            encoding="utf-8",
            errors="replace",
            timeout=30,
        )
        cod_res = run_single_pass_cod_stream(port, args.model, args.prompt)
    finally:
        server.shutdown()
        server.server_close()

    if obs_proc.returncode != 0:
        raise RuntimeError(
            f"internalcot observe mock falhou ({obs_proc.returncode}): stderr={obs_proc.stderr[:400]} stdout={obs_proc.stdout[:400]}"
        )

    # Contabilidade o200k_base — Arm 1: internalcot (2 rodadas HTTP)
    req1 = state.internalcot_requests[0] if state.internalcot_requests else {}
    req2 = state.internalcot_requests[1] if len(state.internalcot_requests) > 1 else {}
    ic_instr_tok = tok(str(req1.get("instructions") or ""))
    ic_tools_tok = tok(json.dumps(req1.get("tools") or [], separators=(",", ":")))
    ic_fixed_per_round = ic_instr_tok + ic_tools_tok
    ic_rounds = len(state.internalcot_requests)
    ic_prompt_tok = tok(args.prompt)
    ic_scratchpad_tok = tok(obs_proc.stderr)
    ic_answer_tok = tok(obs_proc.stdout.strip())
    ic_r2_delta_tok = tok(json.dumps(req2.get("input") or "", separators=(",", ":")))
    # Wire acumulado nos 2 rounds (round 1: fixed+prompt+scratchpad_out; round 2: fixed+prompt+scratchpad+tool_output+answer_out)
    ic_fixed_total_rounds = ic_fixed_per_round * ic_rounds
    ic_wire_total = (
        (ic_fixed_per_round + ic_prompt_tok + ic_scratchpad_tok)
        + (ic_fixed_per_round + ic_prompt_tok + ic_scratchpad_tok + ic_r2_delta_tok + ic_answer_tok)
    )

    # Contabilidade o200k_base — Arm 2: Single-Pass CoD SSE (1 rodada HTTP, 0 tool schemas)
    cod_req = state.cod_requests[0] if state.cod_requests else {}
    cod_instr_tok = tok(str(cod_req.get("instructions") or ""))
    cod_tools_tok = tok(json.dumps(cod_req.get("tools") or [], separators=(",", ":"))) if cod_req.get("tools") else 0
    cod_fixed_per_round = cod_instr_tok + cod_tools_tok
    cod_rounds = len(state.cod_requests)
    cod_scratchpad_tok = tok(cod_res["stderr_draft"])
    cod_answer_tok = tok(cod_res["stdout_answer"])
    cod_stream_out_tok = tok(cod_res["raw_stream_text"])
    cod_wire_total = cod_fixed_per_round + ic_prompt_tok + cod_stream_out_tok

    ic_sep_ok = obs_proc.stdout.strip() == "391" and "340" in obs_proc.stderr
    cod_sep_ok = cod_res["stdout_answer"] == "391" and "340" in cod_res["stderr_draft"] and "<draft>" not in cod_res["stdout_answer"]
    if not ic_sep_ok:
        raise RuntimeError(f"Separacao internalcot falhou: stdout={obs_proc.stdout!r}, stderr={obs_proc.stderr!r}")
    if not cod_sep_ok:
        raise RuntimeError(f"Separacao single-pass CoD falhou: {cod_res!r}")

    comparison = {
        "http_rounds_reduction_pct": pct_saved(cod_rounds, ic_rounds),
        "fixed_overhead_per_round_reduction_pct": pct_saved(cod_fixed_per_round, ic_fixed_per_round),
        "fixed_overhead_total_rounds_reduction_pct": pct_saved(cod_fixed_per_round * cod_rounds, ic_fixed_total_rounds),
        "scratchpad_tokens_reduction_pct": pct_saved(cod_scratchpad_tok, ic_scratchpad_tok),
        "cumulative_wire_tokens_reduction_pct": pct_saved(cod_wire_total, ic_wire_total),
        "tokens_saved_per_turn_wire": ic_wire_total - cod_wire_total,
    }

    report = {
        "schema_version": 2,
        "generated_at": datetime.now(timezone.utc).isoformat(),
        "mode": "offline_local_mock_127_0_0_1",
        "paid_llm_tokens": 0,
        "tokenizer": "o200k_base",
        "model": args.model,
        "note_check": {
            "exit_code": note_proc.returncode,
            "recorded": bool(note_receipt.get("recorded")),
            "stderr_tokens": tok(note_proc.stderr),
            "stdout_receipt_tokens": tok(note_proc.stdout),
        },
        "observe_check": {
            "architecture": "internalcot_2round_tool",
            "exit_code": obs_proc.returncode,
            "http_rounds": ic_rounds,
            "round1_tool_choice": req1.get("tool_choice"),
            "round2_previous_response_id": req2.get("previous_response_id"),
            "stdout_answer": obs_proc.stdout.strip(),
            "stderr_has_scratchpad": len(obs_proc.stderr.strip()) > 0,
            "stream_separation_ok": ic_sep_ok,
            "o200k_accounting": {
                "instructions_tokens": ic_instr_tok,
                "tool_schema_tokens": ic_tools_tok,
                "fixed_turn_overhead_tokens": ic_fixed_per_round,
                "fixed_overhead_all_rounds_tokens": ic_fixed_total_rounds,
                "prompt_tokens": ic_prompt_tok,
                "round2_tool_output_tokens": ic_r2_delta_tok,
                "scratchpad_stderr_tokens": ic_scratchpad_tok,
                "final_answer_stdout_tokens": ic_answer_tok,
                "cumulative_wire_tokens": ic_wire_total,
                "scratchpad_to_answer_ratio": round(ic_scratchpad_tok / max(1, ic_answer_tok), 2),
            },
        },
        "single_pass_cod_check": {
            "architecture": "single_pass_cod_stream",
            "http_rounds": cod_rounds,
            "delta_events_demuxed": cod_res["delta_events"],
            "stdout_answer": cod_res["stdout_answer"],
            "stderr_draft": cod_res["stderr_draft"],
            "stream_separation_ok": cod_sep_ok,
            "o200k_accounting": {
                "instructions_tokens": cod_instr_tok,
                "tool_schema_tokens": cod_tools_tok,
                "fixed_turn_overhead_tokens": cod_fixed_per_round,
                "fixed_overhead_all_rounds_tokens": cod_fixed_per_round * cod_rounds,
                "prompt_tokens": ic_prompt_tok,
                "scratchpad_stderr_tokens": cod_scratchpad_tok,
                "raw_stream_output_tokens": cod_stream_out_tok,
                "final_answer_stdout_tokens": cod_answer_tok,
                "cumulative_wire_tokens": cod_wire_total,
                "scratchpad_to_answer_ratio": round(cod_scratchpad_tok / max(1, cod_answer_tok), 2),
            },
        },
        "comparison": comparison,
    }

    OUTPUT_JSON.parent.mkdir(parents=True, exist_ok=True)
    OUTPUT_JSON.write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")

    print(
        f"INTERNALCOT_2ROUND | rounds={ic_rounds} | fixed/round={ic_fixed_per_round}t "
        f"(instr={ic_instr_tok} + schema={ic_tools_tok}) | fixed_total={ic_fixed_total_rounds}t | "
        f"scratchpad={ic_scratchpad_tok}t | answer={ic_answer_tok}t | wire={ic_wire_total}t"
    )
    print(
        f"SINGLE_PASS_COD    | rounds={cod_rounds} | fixed/round={cod_fixed_per_round}t "
        f"(instr={cod_instr_tok} + schema={cod_tools_tok}) | fixed_total={cod_fixed_per_round * cod_rounds}t | "
        f"scratchpad={cod_scratchpad_tok}t | answer={cod_answer_tok}t | wire={cod_wire_total}t"
    )
    print(
        f"COD_SAVINGS_VS_IC  | rounds=-{comparison['http_rounds_reduction_pct']}% | "
        f"fixed_total=-{comparison['fixed_overhead_total_rounds_reduction_pct']}% | "
        f"scratchpad=-{comparison['scratchpad_tokens_reduction_pct']}% | "
        f"wire=-{comparison['cumulative_wire_tokens_reduction_pct']}% (-{comparison['tokens_saved_per_turn_wire']}t) | "
        f"saved={OUTPUT_JSON}"
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
