#!/usr/bin/env python3
"""
Historical YouTube mod search (2014 → now), one month at a time.

Same review surface as scrape_gui: thumbnail, download link, PASS/FAIL.
Does NOT touch playlists — Export builds a console script for PASS rows only.

  python historical_search_gui.py
"""
from __future__ import annotations

import json
import os
import re
import subprocess
import sys
import threading
import time
import webbrowser
from calendar import monthrange
from concurrent.futures import ThreadPoolExecutor, as_completed
from datetime import date, datetime, timedelta, timezone
from pathlib import Path
from tkinter import BOTH, END, LEFT, RIGHT, X, Y, StringVar, Tk, ttk
from tkinter import messagebox, scrolledtext

import requests

from build_archive_index import process_video
from paths_util import (
    HISTORICAL_DIR,
    HISTORICAL_LIVE,
    HISTORICAL_RESULTS,
    HISTORICAL_STATE,
    OVERRIDES,
    PLAYLIST_DIR,
    PLAYLIST_SYNC,
    PUBLISH,
    WORK,
    ensure_dirs,
)
from publish_index import is_installable

MOD_WORD_RE = re.compile(r"\bmods?\b", re.I)
# SSF2 / Super Smash Flash 2 (accented súper ok)
SSF2_RE = re.compile(
    r"\b(ssf\s*2|ssf2|s[uú]per\s+smash\s+flash(?:\s*2)?|smash\s+flash\s*2)\b",
    re.I,
)
SEARCH_WORKERS = 6
VERIFY_WORKERS = 8

try:
    from PIL import Image, ImageTk
except ImportError:
    Image = None  # type: ignore
    ImageTk = None  # type: ignore

UA = "SSF2ModManager-HistoricalGui/0.1"
THUMB_CACHE = WORK / "cache" / "thumbs"

QUERIES = [
    "SSF2 character mod",
    "SSF2 stage mod",
    "SSF2 mod pack",
    "SSF2 0.9b mod download",
    "SSF2 MediaFire mod",
    "SSF2 Google Drive mod",
    "Super Smash Flash 2 character mod",
    "Super Smash Flash 2 stage mod",
    "Super Smash Flash 2 mod download",
]

START = date(2014, 1, 1)
SEARCH_LIMIT = 40  # per query per month
TYPES = ("character", "stage", "pack")


def _now() -> str:
    return datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")


def load_json(path: Path, default):
    if path.exists():
        try:
            return json.loads(path.read_text(encoding="utf-8"))
        except Exception:
            return default
    return default


def save_json(path: Path, data) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(data, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")


def month_span(start: date, end: date) -> list[tuple[date, date]]:
    out: list[tuple[date, date]] = []
    y, m = start.year, start.month
    while (y, m) <= (end.year, end.month):
        first = date(y, m, 1)
        last = date(y, m, monthrange(y, m)[1])
        if last > end:
            last = end
        if first < start:
            first = start
        out.append((first, last))
        if m == 12:
            y, m = y + 1, 1
        else:
            m += 1
    return out


def verdict(row: dict) -> str:
    return "PASS" if is_installable(row) else "FAIL"


def title_is_ssf2_mod(title: str) -> bool:
    """Fast gate: title must contain both 'mod' and an SSF2 signal."""
    t = title or ""
    return bool(MOD_WORD_RE.search(t) and SSF2_RE.search(t))


def _parse_upload_ymd(raw: str) -> date | None:
    s = (raw or "").strip().replace("-", "")
    if len(s) != 8 or not s.isdigit():
        return None
    try:
        return date(int(s[0:4]), int(s[4:6]), int(s[6:8]))
    except ValueError:
        return None


def yt_search_month(query: str, first: date, last: date, limit: int) -> list[dict]:
    """Flat search for one month via YouTube after:/before: (fast; no per-video fetch)."""
    before = (last + timedelta(days=1)).isoformat()
    q = f"{query} after:{first.isoformat()} before:{before}"
    url = f"ytsearch{limit}:{q}"
    cmd = [
        sys.executable,
        "-m",
        "yt_dlp",
        "--flat-playlist",
        "--print",
        "%(id)s\t%(title)s\t%(upload_date)s\t%(channel)s",
        "--no-warnings",
        "--no-update",
        url,
    ]
    proc = subprocess.run(cmd, capture_output=True, text=True, encoding="utf-8", errors="replace")
    rows = []
    for line in (proc.stdout or "").splitlines():
        parts = line.split("\t")
        if len(parts) < 2 or not parts[0].strip():
            continue
        ud_raw = (parts[2] if len(parts) > 2 else "").strip()
        ud = _parse_upload_ymd(ud_raw)
        # Flat often has NA dates — trust after:/before:; refine after verify.
        upload = ud.isoformat() if ud else ""
        if ud is not None and (ud < first or ud > last):
            continue
        rows.append(
            {
                "id": parts[0].strip(),
                "title": (parts[1] if len(parts) > 1 else "").strip(),
                "upload_date": upload,
                "channel": (parts[3] if len(parts) > 3 else "").strip(),
                "query": query,
                "month": first.strftime("%Y-%m"),
            }
        )
    return rows


def verify_candidate(hit: dict, first: date, last: date, overrides: dict) -> dict | None:
    """Full link/type check for one title-gated candidate."""
    vid = hit["id"]
    title = hit.get("title") or ""
    try:
        row = process_video(vid, title, overrides)
    except Exception:
        return None
    if not row:
        return None
    if hit.get("upload_date"):
        row["uploadDate"] = hit["upload_date"]
    ud = _parse_upload_ymd(str(row.get("uploadDate") or ""))
    if ud is not None and (ud < first or ud > last):
        return None
    if ud is not None:
        row["uploadDate"] = ud.isoformat()
    # Title already gated; re-check title in case process_video cleaned it
    if not title_is_ssf2_mod(str(row.get("title") or title)):
        return None
    row["foundMonth"] = hit.get("month") or first.strftime("%Y-%m")
    row["query"] = hit.get("query") or ""
    row["_verdict"] = verdict(row)
    return row


def known_archive_ids() -> set[str]:
    ids: set[str] = set()
    if PUBLISH.exists():
        try:
            doc = json.loads(PUBLISH.read_text(encoding="utf-8"))
            for e in doc.get("entries") or []:
                vid = str(e.get("youtubeId") or e.get("id") or "").strip()
                if vid:
                    ids.add(vid)
        except Exception:
            pass
    sync = load_json(PLAYLIST_SYNC, {})
    for mt in TYPES:
        for vid in (sync.get("added") or {}).get(mt) or []:
            ids.add(str(vid))
    return ids


def fetch_thumb(video_id: str):
    if not Image or not video_id:
        return None
    THUMB_CACHE.mkdir(parents=True, exist_ok=True)
    path = THUMB_CACHE / f"{video_id}.jpg"
    if not path.exists():
        url = f"https://i.ytimg.com/vi/{video_id}/hqdefault.jpg"
        try:
            r = requests.get(url, timeout=12, headers={"User-Agent": UA})
            if r.status_code >= 400 or not r.content:
                return None
            path.write_bytes(r.content)
        except requests.RequestException:
            return None
    try:
        img = Image.open(path).convert("RGB")
        img.thumbnail((480, 270))
        return img
    except Exception:
        return None


def all_result_rows(results: dict) -> list[dict]:
    rows: list[dict] = []
    by = results.get("byType") or {}
    for mt in list(TYPES) + ["other"]:
        for e in by.get(mt) or []:
            if not e.get("id"):
                continue
            d = dict(e)
            d["_verdict"] = verdict(d)
            rows.append(d)
    # Oldest first — historical scan should read as 2014 → now
    rows.sort(key=lambda r: (str(r.get("uploadDate") or r.get("upload_date") or "9999"), str(r.get("title") or "")))
    return rows


def upsert_result(results: dict, row: dict) -> None:
    mt = str(row.get("modType") or "other").lower()
    if mt not in TYPES:
        mt = "other"
        row["modType"] = mt
    by = results.setdefault("byType", {})
    for bucket in list(TYPES) + ["other"]:
        lst = by.setdefault(bucket, [])
        by[bucket] = [e for e in lst if str(e.get("id")) != row["id"]]
    by.setdefault(mt, []).append(row)
    seen = set(results.get("seen") or [])
    seen.add(row["id"])
    results["seen"] = sorted(seen)
    results["counts"] = {k: len(by.get(k) or []) for k in list(TYPES) + ["other"]}
    results["updatedAt"] = _now()


class Worker:
    def __init__(self, ui: "App"):
        self.ui = ui
        self._stop = threading.Event()
        self._pause = threading.Event()
        self._pause.set()
        self._thread: threading.Thread | None = None

    def start(self) -> None:
        if self._thread and self._thread.is_alive():
            return
        self._stop.clear()
        self._pause.set()
        self._thread = threading.Thread(target=self._run, daemon=True)
        self._thread.start()

    def stop(self) -> None:
        self._stop.set()
        self._pause.set()

    def toggle_pause(self) -> None:
        if self._pause.is_set():
            self._pause.clear()
            self.ui.log("Paused")
        else:
            self._pause.set()
            self.ui.log("Resumed")

    def _wait(self) -> bool:
        while not self._stop.is_set():
            if self._pause.is_set():
                return True
            time.sleep(0.2)
        return False

    def _run(self) -> None:
        ensure_dirs()
        today = date.today()
        months = month_span(START, today)
        state = load_json(
            HISTORICAL_STATE,
            {"doneMonths": [], "cursor": None, "startedAt": _now()},
        )
        results = load_json(
            HISTORICAL_RESULTS,
            {"byType": {"character": [], "stage": [], "pack": [], "other": []}, "seen": []},
        )
        seen: set[str] = set(results.get("seen") or [])
        seen |= known_archive_ids()
        overrides = load_json(OVERRIDES, {})

        done = set(state.get("doneMonths") or [])
        pending = [(a, b) for a, b in months if a.strftime("%Y-%m") not in done]
        total = len(months)
        finished = total - len(pending)
        self.ui.set_progress(finished, total, "Starting…")

        lock = threading.Lock()

        for first, last in pending:
            if self._stop.is_set():
                break
            if not self._wait():
                break
            key = first.strftime("%Y-%m")
            self.ui.log(f"=== {key}  searching {len(QUERIES)} queries in parallel ===")
            self.ui.set_status(f"{key}  searching…")
            save_json(HISTORICAL_LIVE, {"month": key, "phase": "search", "at": _now()})

            # Parallel flat searches (cheap)
            search_hits: list[dict] = []
            with ThreadPoolExecutor(max_workers=SEARCH_WORKERS) as pool:
                futs = {
                    pool.submit(yt_search_month, q, first, last, SEARCH_LIMIT): q for q in QUERIES
                }
                for fut in as_completed(futs):
                    if self._stop.is_set():
                        break
                    q = futs[fut]
                    try:
                        search_hits.extend(fut.result() or [])
                    except Exception as e:
                        self.ui.log(f"  [err] {q}: {e}")

            # Title gate in memory — no per-skip log spam
            candidates: list[dict] = []
            skipped = 0
            already = 0
            for hit in search_hits:
                vid = hit["id"]
                if vid in seen:
                    already += 1
                    continue
                if not title_is_ssf2_mod(hit.get("title") or ""):
                    seen.add(vid)
                    skipped += 1
                    continue
                seen.add(vid)
                candidates.append(hit)

            self.ui.log(
                f"  hits={len(search_hits)}  candidates={len(candidates)}  "
                f"title-skip={skipped}  already={already}"
            )

            month_new = 0
            month_pass = 0
            if candidates and not self._stop.is_set() and self._wait():
                self.ui.set_status(f"{key}  verifying {len(candidates)}…")
                save_json(
                    HISTORICAL_LIVE,
                    {"month": key, "phase": "verify", "n": len(candidates), "at": _now()},
                )
                with ThreadPoolExecutor(max_workers=VERIFY_WORKERS) as pool:
                    futs = [
                        pool.submit(verify_candidate, hit, first, last, overrides)
                        for hit in candidates
                    ]
                    for fut in as_completed(futs):
                        if self._stop.is_set():
                            break
                        if not self._wait():
                            break
                        row = None
                        try:
                            row = fut.result()
                        except Exception as e:
                            self.ui.log(f"  [verify err] {e}")
                        if not row:
                            continue
                        with lock:
                            upsert_result(results, row)
                            month_new += 1
                            if row.get("_verdict") == "PASS":
                                month_pass += 1
                        self.ui.on_found(row)

            done.add(key)
            state["doneMonths"] = sorted(done)
            state["cursor"] = key
            state["updatedAt"] = _now()
            results["seen"] = sorted(seen)
            save_json(HISTORICAL_STATE, state)
            save_json(HISTORICAL_RESULTS, results)
            finished += 1
            counts = results.get("counts") or {}
            self.ui.set_progress(
                finished, total, f"Finished {key} (+{month_new} new, {month_pass} PASS)"
            )
            self.ui.log(f"  done {key}: +{month_new} ({month_pass} PASS)  totals={counts}")
            self.ui.refresh_counts(results)

        self.ui.set_status("Idle" if self._stop.is_set() else "Complete")
        self.ui.log("Worker stopped" if self._stop.is_set() else "All months complete")
        self.ui.on_worker_done()


class App:
    def __init__(self, root: Tk):
        self.root = root
        root.title("SSF2 Historical Mod Search (2014 → now, month-by-month)")
        root.geometry("1180x720")
        root.minsize(900, 560)

        self.status = StringVar(value="Idle")
        self.progress = StringVar(value="")
        self.counts = StringVar(value="")
        self.title_text = StringVar(value="")
        self.detail_text = StringVar(value="Select a video")
        self._worker = Worker(self)
        self._rows_by_id: dict[str, dict] = {}
        self._photo = None
        self._thumb_job = 0

        top = ttk.Frame(root, padding=8)
        top.pack(fill=X)
        ttk.Button(top, text="Start", command=self._start).pack(side=LEFT, padx=2)
        ttk.Button(top, text="Pause / Resume", command=self._worker.toggle_pause).pack(side=LEFT, padx=2)
        ttk.Button(top, text="Stop", command=self._stop).pack(side=LEFT, padx=2)
        ttk.Button(top, text="Export PASS → console", command=self._export_console).pack(side=LEFT, padx=8)
        ttk.Button(top, text="Open results folder", command=self._open_folder).pack(side=LEFT, padx=2)
        ttk.Label(top, textvariable=self.status).pack(side=RIGHT, padx=8)

        mid = ttk.Frame(root, padding=(8, 0))
        mid.pack(fill=X)
        ttk.Label(mid, textvariable=self.progress).pack(anchor="w")
        self.bar = ttk.Progressbar(mid, mode="determinate", maximum=100)
        self.bar.pack(fill=X, pady=4)
        ttk.Label(mid, textvariable=self.counts).pack(anchor="w")

        body = ttk.Panedwindow(root, orient="horizontal")
        body.pack(fill=BOTH, expand=True, padx=8, pady=8)

        left = ttk.Frame(body, padding=4)
        right = ttk.Frame(body, padding=4)
        body.add(left, weight=2)
        body.add(right, weight=3)

        self.preview = ttk.Label(
            left, text="No thumbnail", anchor="center", background="#1a1a1a", foreground="#ccc"
        )
        self.preview.pack(fill=X, pady=(0, 8))
        self.preview.bind("<Button-1>", self._open_youtube)

        ttk.Label(left, textvariable=self.title_text, wraplength=460, font=("Segoe UI", 12, "bold")).pack(
            anchor="w", fill=X
        )
        ttk.Label(left, textvariable=self.detail_text, wraplength=460, justify="left").pack(
            anchor="w", fill=X, pady=(6, 0)
        )

        btns = ttk.Frame(left)
        btns.pack(fill=X, pady=10)
        ttk.Button(btns, text="Open YouTube", command=self._open_youtube).pack(side=LEFT, padx=(0, 6))
        ttk.Button(btns, text="Open download", command=self._open_download).pack(side=LEFT, padx=(0, 6))

        ttk.Label(left, text="Log").pack(anchor="w", pady=(8, 0))
        self.log_box = scrolledtext.ScrolledText(left, height=10, wrap="word")
        self.log_box.pack(fill=BOTH, expand=True)

        cols = ("verdict", "type", "link", "host", "title")
        self.tree = ttk.Treeview(right, columns=cols, show="headings", selectmode="browse")
        self.tree.heading("verdict", text="Result")
        self.tree.heading("type", text="Type")
        self.tree.heading("link", text="Link")
        self.tree.heading("host", text="Host")
        self.tree.heading("title", text="Title")
        self.tree.column("verdict", width=64, anchor="center")
        self.tree.column("type", width=80, anchor="center")
        self.tree.column("link", width=80, anchor="center")
        self.tree.column("host", width=80, anchor="center")
        self.tree.column("title", width=420, anchor="w")
        sy = ttk.Scrollbar(right, orient="vertical", command=self.tree.yview)
        self.tree.configure(yscrollcommand=sy.set)
        self.tree.pack(side=LEFT, fill=BOTH, expand=True)
        sy.pack(side=RIGHT, fill=Y)
        self.tree.tag_configure("PASS", foreground="#0a7a2f")
        self.tree.tag_configure("FAIL", foreground="#a11818")
        self.tree.bind("<<TreeviewSelect>>", self._on_select)
        self.tree.bind("<Double-1>", self._open_youtube)

        results = load_json(HISTORICAL_RESULTS, {})
        self.refresh_counts(results)
        self._reload_list(results)
        state = load_json(HISTORICAL_STATE, {})
        done = len(state.get("doneMonths") or [])
        months = month_span(START, date.today())
        self.set_progress(done, len(months), f"Resumable: {done}/{len(months)} months done")

    def log(self, msg: str) -> None:
        def _():
            self.log_box.insert(END, msg + "\n")
            self.log_box.see(END)

        self.root.after(0, _)

    def set_status(self, s: str) -> None:
        self.root.after(0, lambda: self.status.set(s))

    def set_progress(self, done: int, total: int, label: str) -> None:
        def _():
            self.progress.set(f"{label}  ({done}/{total} months)")
            self.bar["maximum"] = max(1, total)
            self.bar["value"] = done

        self.root.after(0, _)

    def refresh_counts(self, results: dict) -> None:
        rows = all_result_rows(results) if results else list(self._rows_by_id.values())
        if results:
            rows = all_result_rows(results)
        passes = sum(1 for r in rows if r.get("_verdict") == "PASS")
        fails = len(rows) - passes
        counts = (results or {}).get("counts") or {}
        text = (
            f"Reviewed {len(rows)}  ·  PASS {passes}  ·  FAIL {fails}   |   "
            + "  ".join(f"{k}={counts.get(k, 0)}" for k in ("character", "stage", "pack", "other"))
        )

        def _():
            self.counts.set(text)

        self.root.after(0, _)

    def _tree_values(self, row: dict) -> tuple:
        v = row.get("_verdict") or verdict(row)
        return (
            v,
            str(row.get("modType") or ""),
            str(row.get("linkStatus") or ""),
            str(row.get("host") or ""),
            str(row.get("title") or row.get("id") or "")[:120],
        )

    def _reload_list(self, results: dict) -> None:
        rows = all_result_rows(results)
        selected = self._selected_id()
        self._rows_by_id = {r["id"]: r for r in rows}
        self.tree.delete(*self.tree.get_children())
        for r in rows:
            v = r["_verdict"]
            self.tree.insert("", END, iid=r["id"], values=self._tree_values(r), tags=(v,))
        if selected and selected in self._rows_by_id:
            self._select_id(selected)
        elif rows:
            self._select_id(rows[0]["id"])

    def on_found(self, row: dict) -> None:
        def _():
            vid = row["id"]
            v = row.get("_verdict") or verdict(row)
            row["_verdict"] = v
            self._rows_by_id[vid] = row
            if self.tree.exists(vid):
                self.tree.item(vid, values=self._tree_values(row), tags=(v,))
            else:
                self.tree.insert("", 0, iid=vid, values=self._tree_values(row), tags=(v,))
            # keep list from growing forever in the widget
            kids = self.tree.get_children()
            if len(kids) > 500:
                old = kids[-1]
                self.tree.delete(old)
            self._select_id(vid)
            self.refresh_counts({"byType": {}, "counts": {}})
            # recount from live map
            passes = sum(1 for r in self._rows_by_id.values() if r.get("_verdict") == "PASS")
            fails = len(self._rows_by_id) - passes
            by_mt: dict[str, int] = {}
            for r in self._rows_by_id.values():
                mt = str(r.get("modType") or "other")
                by_mt[mt] = by_mt.get(mt, 0) + 1
            self.counts.set(
                f"Reviewed {len(self._rows_by_id)}  ·  PASS {passes}  ·  FAIL {fails}   |   "
                + "  ".join(f"{k}={by_mt.get(k, 0)}" for k in ("character", "stage", "pack", "other"))
            )

        self.root.after(0, _)

    def on_worker_done(self) -> None:
        self.set_status("Idle")
        results = load_json(HISTORICAL_RESULTS, {})
        self.root.after(0, lambda: self._reload_list(results))
        self.refresh_counts(results)

    def _selected_id(self) -> str:
        sel = self.tree.selection()
        return sel[0] if sel else ""

    def _select_id(self, vid: str) -> None:
        if not vid or vid not in self._rows_by_id:
            return
        try:
            self.tree.selection_set(vid)
            self.tree.see(vid)
            self._show_row(self._rows_by_id[vid])
        except Exception:
            pass

    def _on_select(self, _evt=None) -> None:
        vid = self._selected_id()
        if vid and vid in self._rows_by_id:
            self._show_row(self._rows_by_id[vid])

    def _show_row(self, row: dict) -> None:
        vid = row["id"]
        self.title_text.set(str(row.get("title") or vid))
        v = row.get("_verdict") or verdict(row)
        self.detail_text.set(
            f"{v}  ·  {row.get('modType') or '?'}  ·  {row.get('linkStatus') or '?'}\n"
            f"by {row.get('creator') or '?'}  ·  {row.get('uploadDate') or row.get('upload_date') or '?'}\n"
            f"{row.get('host') or '—'}  {row.get('downloadLink') or ''}\n"
            f"{(row.get('descriptionSummary') or '')[:200]}"
        )
        self._thumb_job += 1
        job = self._thumb_job

        def work():
            img = fetch_thumb(vid)
            self.root.after(0, lambda: self._apply_thumb(job, img))

        threading.Thread(target=work, daemon=True).start()

    def _apply_thumb(self, job: int, img) -> None:
        if job != self._thumb_job:
            return
        if img is None or ImageTk is None:
            self.preview.configure(image="", text="No thumbnail")
            self._photo = None
            return
        self._photo = ImageTk.PhotoImage(img)
        self.preview.configure(image=self._photo, text="")

    def _open_youtube(self, _evt=None) -> None:
        vid = self._selected_id()
        if not vid:
            return
        row = self._rows_by_id.get(vid) or {}
        webbrowser.open(str(row.get("youtubeUrl") or f"https://www.youtube.com/watch?v={vid}"))

    def _open_download(self) -> None:
        vid = self._selected_id()
        row = self._rows_by_id.get(vid) or {}
        url = str(row.get("downloadLink") or "").strip()
        if url.startswith("http"):
            webbrowser.open(url)
        else:
            messagebox.showinfo("Download", "No download link on this row.")

    def _start(self) -> None:
        self._worker.start()
        self.log("Worker started (one month at a time; verifies each find)")

    def _stop(self) -> None:
        self._worker.stop()
        self.log("Stop requested…")

    def _open_folder(self) -> None:
        ensure_dirs()
        os.startfile(str(HISTORICAL_DIR))  # noqa: S606

    def _export_console(self) -> None:
        results = load_json(HISTORICAL_RESULTS, {})
        by = results.get("byType") or {}
        ids = {mt: [] for mt in TYPES}
        for mt in TYPES:
            for e in by.get(mt) or []:
                if is_installable(e) and e.get("id"):
                    ids[mt].append(e["id"])
        sync = load_json(PLAYLIST_SYNC, {})
        existing = {
            mt: ((sync.get("playlists") or {}).get(mt) or {}).get("id")
            for mt in TYPES
        }
        existing = {k: v for k, v in existing.items() if v}
        try:
            import build_playlist_console_script as b

            titles = b.TITLES
            descs = b.DESCS
        except Exception:
            titles = {
                "character": "SSF2 Mod Manager — Characters (YouTube Archive)",
                "stage": "SSF2 Mod Manager — Stages (YouTube Archive)",
                "pack": "SSF2 Mod Manager — Packs (YouTube Archive)",
            }
            descs = {mt: "" for mt in TYPES}

        payload = {
            "titles": titles,
            "descriptions": descs,
            "ids": ids,
            "existingPlaylistIds": existing,
            "chunk": 40,
            "privacy": "UNLISTED",
        }
        ensure_dirs()
        save_json(HISTORICAL_DIR / "playlist_ids_by_type.json", ids)
        js = _make_add_only_js(payload)
        js_path = PLAYLIST_DIR / "historical_add_console.js"
        js_path.write_text(js, encoding="utf-8")
        try:
            self.root.clipboard_clear()
            self.root.clipboard_append(js)
            clipped = True
        except Exception:
            clipped = False
        msg = (
            f"PASS only → {js_path}\n"
            f"character={len(ids['character'])} stage={len(ids['stage'])} pack={len(ids['pack'])}"
        )
        if clipped:
            msg += "\n\nCopied to clipboard — paste on www.youtube.com"
        if not existing:
            msg += "\n\nNo playlist ids in playlist_sync.json — set window.__PS_PLAYLISTS first."
        messagebox.showinfo("Export", msg)


def _make_add_only_js(payload: dict) -> str:
    return f"""
/* Historical PASS finds → add to existing UNLISTED playlists
 * Paste on https://www.youtube.com (account that owns the playlists).
 * Optional: window.__PS_PLAYLISTS = {{character:'PLxx', stage:'PLyy', pack:'PLzz'}}
 */
(async () => {{
  const CFG = {json.dumps(payload, ensure_ascii=False)};
  if (window.__PS_PLAYLISTS) Object.assign(CFG.existingPlaylistIds || (CFG.existingPlaylistIds = {{}}), window.__PS_PLAYLISTS);
  if (!Object.keys(CFG.existingPlaylistIds || {{}}).length) {{
    console.error('Set playlist ids: window.__PS_PLAYLISTS = {{character:\\'PL…\\', stage:\\'PL…\\', pack:\\'PL…\\'}}');
    return;
  }}
  const sleep = (ms) => new Promise((r) => setTimeout(r, ms));
  const yt = window.ytcfg?.data_ || {{}};
  const key = yt.INNERTUBE_API_KEY;
  const context = yt.INNERTUBE_CONTEXT;
  if (!key || !context) {{ console.error('ytcfg missing'); return; }}
  function cookie(name) {{
    const m = document.cookie.match(new RegExp('(?:^|; )' + name + '=([^;]*)'));
    return m ? decodeURIComponent(m[1]) : '';
  }}
  async function sha1Hex(text) {{
    const buf = await crypto.subtle.digest('SHA-1', new TextEncoder().encode(text));
    return [...new Uint8Array(buf)].map((b) => b.toString(16).padStart(2, '0')).join('');
  }}
  async function authHeaders() {{
    const headers = {{
      'Content-Type': 'application/json',
      'X-YouTube-Client-Name': String(yt.INNERTUBE_CONTEXT_CLIENT_NAME ?? '1'),
      'X-YouTube-Client-Version': yt.INNERTUBE_CONTEXT_CLIENT_VERSION || '',
    }};
    if (yt.ID_TOKEN) headers['X-Youtube-Identity-Token'] = yt.ID_TOKEN;
    const sapisid = cookie('SAPISID') || cookie('__Secure-3PAPISID');
    if (sapisid) {{
      const ts = Math.floor(Date.now() / 1000);
      headers['Authorization'] = 'SAPISIDHASH ' + ts + '_' + (await sha1Hex(ts + ' ' + sapisid + ' https://www.youtube.com'));
      headers['X-Origin'] = 'https://www.youtube.com';
    }}
    return headers;
  }}
  async function addChunk(playlistId, videoIds) {{
    const headers = await authHeaders();
    const actions = videoIds.map((id) => ({{ action: 'ACTION_ADD_VIDEO', addedVideoId: id }}));
    const r = await fetch('/youtubei/v1/browse/edit_playlist?key=' + encodeURIComponent(key) + '&prettyPrint=false', {{
      method: 'POST', credentials: 'include', headers,
      body: JSON.stringify({{ context, playlistId, actions }}),
    }});
    if (!r.ok) throw new Error(await r.text());
  }}
  const result = {{ added: {{}}, errors: [] }};
  for (const mt of ['character', 'stage', 'pack']) {{
    const pl = CFG.existingPlaylistIds[mt];
    const ids = CFG.ids[mt] || [];
    if (!pl) {{ console.warn('skip', mt); continue; }}
    console.log('[playlist]', mt, pl, 'videos', ids.length);
    let ok = 0;
    for (let i = 0; i < ids.length; i += (CFG.chunk || 40)) {{
      const chunk = ids.slice(i, i + (CFG.chunk || 40));
      try {{
        await addChunk(pl, chunk);
        ok += chunk.length;
        console.log('[add]', mt, ok + '/' + ids.length);
      }} catch (e) {{
        console.warn('[chunk]', mt, e);
        for (const vid of chunk) {{
          try {{ await addChunk(pl, [vid]); ok += 1; }}
          catch (e2) {{ result.errors.push({{ mt, vid, error: String(e2) }}); }}
          await sleep(150);
        }}
      }}
      await sleep(400);
    }}
    result.added[mt] = ok;
  }}
  console.log('%cDONE', 'color:lime;font-size:16px', result);
  return result;
}})();
""".strip() + "\n"


def main() -> int:
    ensure_dirs()
    if Image is None:
        messagebox.showerror("Missing Pillow", "pip install Pillow")
        return 1
    root = Tk()
    try:
        root.call("tk", "scaling", 1.25)
    except Exception:
        pass
    style = ttk.Style()
    if "vista" in style.theme_names():
        style.theme_use("vista")
    App(root)
    root.mainloop()
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
