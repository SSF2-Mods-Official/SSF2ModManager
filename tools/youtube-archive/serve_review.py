#!/usr/bin/env python3
"""Local review board: http://127.0.0.1:8765 — keyboard classify + pick working links."""
from __future__ import annotations

import json
import sys
from http.server import SimpleHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from urllib.parse import parse_qs, urlparse

import pandas as pd

from paths_util import OVERRIDES, REVIEW_CSV, WORK, ensure_dirs

HERE = Path(__file__).resolve().parent
REVIEW_DIR = HERE / "review"


class Handler(SimpleHTTPRequestHandler):
    def __init__(self, *args, **kwargs):
        super().__init__(*args, directory=str(REVIEW_DIR), **kwargs)

    def log_message(self, fmt, *args):
        sys.stderr.write("%s - %s\n" % (self.address_string(), fmt % args))

    def do_GET(self):
        parsed = urlparse(self.path)
        if parsed.path == "/api/queue":
            self._json(self._queue())
            return
        if parsed.path == "/api/overrides":
            self._json(self._load_overrides())
            return
        return super().do_GET()

    def do_POST(self):
        parsed = urlparse(self.path)
        length = int(self.headers.get("Content-Length") or 0)
        body = self.rfile.read(length) if length else b"{}"
        try:
            data = json.loads(body.decode("utf-8") or "{}")
        except json.JSONDecodeError:
            self.send_error(400, "bad json")
            return
        if parsed.path == "/api/override":
            ov = self._load_overrides()
            vid = str(data.get("id") or "")
            if not vid:
                self.send_error(400, "missing id")
                return
            cur = ov.get(vid) or {}
            for k in (
                "modType",
                "permission",
                "linkStatus",
                "downloadLink",
                "host",
                "onGameBanana",
                "notes",
                "skip",
            ):
                if k in data:
                    cur[k] = data[k]
            ov[vid] = cur
            OVERRIDES.write_text(json.dumps(ov, indent=2, ensure_ascii=False), encoding="utf-8")
            self._json({"ok": True, "overrides": cur})
            return
        self.send_error(404)

    def _load_overrides(self) -> dict:
        if OVERRIDES.exists():
            return json.loads(OVERRIDES.read_text(encoding="utf-8"))
        return {}

    def _queue(self) -> dict:
        ensure_dirs()
        if not REVIEW_CSV.exists():
            return {"rows": [], "error": f"missing {REVIEW_CSV}"}
        df = pd.read_csv(REVIEW_CSV)
        ov = self._load_overrides()
        rows = []
        for _, r in df.iterrows():
            row = {k: ("" if pd.isna(v) else v) for k, v in r.to_dict().items()}
            vid = str(row.get("id") or "")
            if vid in ov:
                for k, v in ov[vid].items():
                    row[k] = v
            # Skip fully decided packs / others marked skip
            if ov.get(vid, {}).get("skip"):
                continue
            rows.append(row)
        return {"rows": rows}

    def _json(self, obj):
        raw = json.dumps(obj, ensure_ascii=False).encode("utf-8")
        self.send_response(200)
        self.send_header("Content-Type", "application/json; charset=utf-8")
        self.send_header("Content-Length", str(len(raw)))
        self.end_headers()
        self.wfile.write(raw)


def main() -> int:
    ensure_dirs()
    REVIEW_DIR.mkdir(parents=True, exist_ok=True)
    host, port = "127.0.0.1", 8765
    print(f"Review board: http://{host}:{port}/")
    print(f"Overrides → {OVERRIDES}")
    print("Keys: 1=character 2=stage 3=pack/skip  W=mark working  D=dead  R=restrictive  E=explicit  N=next  P=prev")
    httpd = ThreadingHTTPServer((host, port), Handler)
    try:
        httpd.serve_forever()
    except KeyboardInterrupt:
        print("\nbye")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
