# -*- coding: utf-8 -*-
"""Сервер игры «Две Искры» и общая книга результатов в локальной сети."""

from __future__ import annotations

import argparse
import json
import os
import re
import sys
import threading
from http.server import SimpleHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from urllib.parse import urlparse

ROOT = Path(__file__).resolve().parents[1] / "web"
DATA = Path(os.environ.get("SPELLHAND_DATA", Path(__file__).resolve().parent / "data"))
LOCK = threading.Lock()
NAME_RE = re.compile(r"[^0-9A-Za-zА-Яа-яЁё \-]")
ID_RE = re.compile(r"^[A-Za-z0-9\-]{1,64}$")


def clean_name(value: object) -> str:
    name = NAME_RE.sub("", str(value))[:32].strip()
    return name or "Искра"


def read_json(path: Path, fallback):
    try:
        return json.loads(path.read_text(encoding="utf-8"))
    except (OSError, json.JSONDecodeError):
        return fallback


def write_json(path: Path, payload) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(payload, ensure_ascii=False, indent=2), encoding="utf-8")


def load_board() -> list:
    data = read_json(DATA / "board.json", [])
    return data if isinstance(data, list) else []


def load_feedback() -> list:
    data = read_json(DATA / "feedback.json", [])
    return data if isinstance(data, list) else []


class Handler(SimpleHTTPRequestHandler):
    def __init__(self, *args, **kwargs):
        super().__init__(*args, directory=str(ROOT), **kwargs)

    def end_headers(self):
        self.send_header("Cache-Control", "no-cache")
        super().end_headers()

    def do_GET(self):
        path = urlparse(self.path).path
        if path == "/api/health":
            return self._send({"ok": True, "stream": "emg-2ch"})
        if path == "/api/board":
            return self._send({"players": load_board()})
        if path == "/api/feedback":
            return self._send({"items": load_feedback()})
        return super().do_GET()

    def do_POST(self):
        path = urlparse(self.path).path
        length = int(self.headers.get("Content-Length", "0") or 0)
        if length > 8192:
            return self._send({"error": "too large"}, 413)
        raw = self.rfile.read(length) if length else b"{}"
        try:
            payload = json.loads(raw.decode("utf-8"))
        except json.JSONDecodeError:
            return self._send({"error": "bad json"}, 400)
        if path == "/api/result":
            return self._result(payload)
        if path == "/api/feedback":
            return self._feedback(payload)
        return self._send({"error": "not found"}, 404)

    def _result(self, payload: dict):
        ident = str(payload.get("id", ""))
        if not ID_RE.match(ident):
            return self._send({"error": "bad id"}, 400)
        try:
            rating = float(payload.get("rating"))
            isolation = float(payload.get("isolation"))
            median = float(payload.get("medianRt"))
        except (TypeError, ValueError):
            return self._send({"error": "bad numbers"}, 400)
        if not (0 <= rating <= 3000 and 0 <= isolation <= 1 and 0 <= median <= 10000):
            return self._send({"error": "out of range"}, 400)
        entry = {
            "id": ident,
            "name": clean_name(payload.get("name")),
            "rating": round(rating),
            "isolation": round(isolation, 3),
            "medianRt": round(median),
        }
        with LOCK:
            board = [item for item in load_board() if item.get("id") != ident]
            board.append(entry)
            board.sort(key=lambda item: item.get("rating", 0), reverse=True)
            write_json(DATA / "board.json", board[:100])
        return self._send({"ok": True, "player": entry})

    def _feedback(self, payload: dict):
        ident = str(payload.get("id", "anon"))[:64]
        items = payload.get("items")
        if not isinstance(items, list):
            return self._send({"error": "bad items"}, 400)
        clean = []
        for item in items[-20:]:
            if not isinstance(item, dict):
                continue
            load = item.get("load")
            if load not in {"hard", "ok", "easy"}:
                continue
            clean.append(
                {
                    "id": ident,
                    "level": item.get("level"),
                    "load": load,
                    "passed": bool(item.get("passed")),
                }
            )
        with LOCK:
            stored = load_feedback()
            stored.extend(clean)
            write_json(DATA / "feedback.json", stored[-500:])
        return self._send({"ok": True, "stored": len(clean)})

    def _send(self, payload, status: int = 200):
        body = json.dumps(payload, ensure_ascii=False).encode("utf-8")
        self.send_response(status)
        self.send_header("Content-Type", "application/json; charset=utf-8")
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)

    def log_message(self, fmt: str, *args):
        try:
            sys.stdout.write("%s - %s\n" % (self.address_string(), fmt % args))
        except UnicodeError:
            sys.stdout.write(self.address_string() + "\n")


def make_server(host: str = "127.0.0.1", port: int = 8765) -> ThreadingHTTPServer:
    DATA.mkdir(parents=True, exist_ok=True)
    return ThreadingHTTPServer((host, port), Handler)


def main() -> None:
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    parser = argparse.ArgumentParser(description="Сервер игры Две Искры")
    parser.add_argument("--host", default="127.0.0.1")
    parser.add_argument("--port", type=int, default=8765)
    parser.add_argument("--lan", action="store_true", help="слушать все сетевые интерфейсы")
    args = parser.parse_args()
    host = "0.0.0.0" if args.lan else args.host
    server = make_server(host, args.port)
    print(f"Две Искры: http://127.0.0.1:{args.port}")
    if args.lan:
        print("Сервер слушает локальную сеть. На телефоне открой IP этого компьютера и тот же порт.")
    try:
        server.serve_forever()
    except KeyboardInterrupt:
        print("\nОстановлено.")


if __name__ == "__main__":
    main()
