#!/usr/bin/env python3
"""Live scrape progress GUI: scrollable review list, pass/fail, thumbnail + title."""
from __future__ import annotations

import json
import threading
import webbrowser
from tkinter import BOTH, END, LEFT, RIGHT, X, Y, StringVar, Tk, ttk
from tkinter import messagebox

import pandas as pd
import requests

from paths_util import LIVE, REVIEW_CSV, WORK, ensure_dirs
from publish_index import is_installable

try:
    from PIL import Image, ImageTk
except ImportError:
    Image = None  # type: ignore
    ImageTk = None  # type: ignore

UA = "SSF2ModManager-ArchiveGui/0.1"
THUMB_CACHE = WORK / "cache" / "thumbs"
POLL_MS = 1000


def verdict(row: dict) -> str:
    return "PASS" if is_installable(row) else "FAIL"


def load_rows() -> list[dict]:
    if not REVIEW_CSV.exists():
        return []
    try:
        df = pd.read_csv(REVIEW_CSV)
    except Exception:
        return []
    rows = []
    for _, r in df.iterrows():
        d = r.to_dict()
        d["id"] = str(d.get("id") or "")
        if not d["id"] or d["id"] == "nan":
            continue
        d["_verdict"] = verdict(d)
        rows.append(d)
    rows.sort(key=lambda r: (str(r.get("uploadDate") or ""), str(r.get("title") or "")), reverse=True)
    return rows


def load_live() -> dict:
    if not LIVE.exists():
        return {}
    try:
        return json.loads(LIVE.read_text(encoding="utf-8"))
    except Exception:
        return {}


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


class ScrapeGui:
    def __init__(self, root: Tk):
        self.root = root
        root.title("YouTube Archive Scrape")
        root.geometry("1100x680")
        root.minsize(860, 520)

        self.status = StringVar(value="Loading…")
        self.progress_text = StringVar(value="")
        self.title_text = StringVar(value="")
        self.detail_text = StringVar(value="Select a video")
        self._rows_by_id: dict[str, dict] = {}
        self._order: list[str] = []
        self._photo = None
        self._thumb_job = 0
        self._last_live_id = ""
        self._last_mtime = 0.0
        self._follow_live = True

        top = ttk.Frame(root, padding=8)
        top.pack(fill=X)
        ttk.Label(top, textvariable=self.status, font=("Segoe UI", 11, "bold")).pack(anchor="w")
        self.bar = ttk.Progressbar(top, mode="determinate", maximum=100)
        self.bar.pack(fill=X, pady=(6, 2))
        ttk.Label(top, textvariable=self.progress_text).pack(anchor="w")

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
        ttk.Button(btns, text="Follow live", command=self._enable_follow).pack(side=LEFT)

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

        self.root.after(200, self.refresh)
        self.root.after(POLL_MS, self._tick)

    def _enable_follow(self):
        self._follow_live = True
        live = load_live()
        cid = str(live.get("current_id") or "")
        if cid:
            self._select_id(cid)

    def _tick(self):
        self.refresh()
        self.root.after(POLL_MS, self._tick)

    def refresh(self):
        ensure_dirs()
        mtime = REVIEW_CSV.stat().st_mtime if REVIEW_CSV.exists() else 0.0
        live = load_live()
        phase = str(live.get("phase") or "—")
        status = str(live.get("status") or "idle")
        idx = int(live.get("index") or 0)
        total = int(live.get("total") or 0)
        if total > 0:
            self.bar["maximum"] = max(total, 1)
            self.bar["value"] = min(idx, total)
            self.progress_text.set(f"{phase}: {idx}/{total} ({100.0 * idx / total:.0f}%) — {status}")
        else:
            self.bar["value"] = 0
            self.progress_text.set(f"{phase} — {status}")

        if mtime != self._last_mtime:
            self._last_mtime = mtime
            self._reload_list()

        passes = sum(1 for r in self._rows_by_id.values() if r.get("_verdict") == "PASS")
        fails = len(self._rows_by_id) - passes
        self.status.set(f"Reviewed {len(self._rows_by_id)}  ·  PASS {passes}  ·  FAIL {fails}")

        live_id = str(live.get("current_id") or "")
        if self._follow_live and live_id and live_id != self._last_live_id:
            self._last_live_id = live_id
            self._select_id(live_id)

    def _reload_list(self):
        rows = load_rows()
        selected = self._selected_id()
        self._rows_by_id = {r["id"]: r for r in rows}
        self._order = [r["id"] for r in rows]
        self.tree.delete(*self.tree.get_children())
        for r in rows:
            vid = r["id"]
            v = r["_verdict"]
            self.tree.insert(
                "",
                END,
                iid=vid,
                values=(
                    v,
                    str(r.get("modType") or ""),
                    str(r.get("linkStatus") or ""),
                    str(r.get("host") or ""),
                    str(r.get("title") or vid)[:120],
                ),
                tags=(v,),
            )
        if selected and selected in self._rows_by_id:
            self._select_id(selected)
        elif self._order:
            self._select_id(self._order[0])

    def _selected_id(self) -> str:
        sel = self.tree.selection()
        return sel[0] if sel else ""

    def _select_id(self, vid: str):
        if not vid or vid not in self._rows_by_id:
            return
        try:
            self.tree.selection_set(vid)
            self.tree.see(vid)
            self._show_row(self._rows_by_id[vid])
        except Exception:
            pass

    def _on_select(self, _evt=None):
        self._follow_live = False
        vid = self._selected_id()
        if vid and vid in self._rows_by_id:
            self._show_row(self._rows_by_id[vid])

    def _show_row(self, row: dict):
        vid = row["id"]
        self.title_text.set(str(row.get("title") or vid))
        v = row.get("_verdict") or verdict(row)
        self.detail_text.set(
            f"{v}  ·  {row.get('modType') or '?'}  ·  {row.get('linkStatus') or '?'}\n"
            f"by {row.get('creator') or '?'}  ·  {row.get('uploadDate') or '?'}\n"
            f"{row.get('host') or '—'}  {row.get('downloadLink') or ''}"
        )
        self._thumb_job += 1
        job = self._thumb_job

        def work():
            img = fetch_thumb(vid)
            self.root.after(0, lambda: self._apply_thumb(job, img))

        threading.Thread(target=work, daemon=True).start()

    def _apply_thumb(self, job: int, img):
        if job != self._thumb_job:
            return
        if img is None or ImageTk is None:
            self.preview.configure(image="", text="No thumbnail")
            self._photo = None
            return
        self._photo = ImageTk.PhotoImage(img)
        self.preview.configure(image=self._photo, text="")

    def _open_youtube(self, _evt=None):
        vid = self._selected_id()
        if not vid:
            return
        row = self._rows_by_id.get(vid) or {}
        webbrowser.open(str(row.get("youtubeUrl") or f"https://www.youtube.com/watch?v={vid}"))

    def _open_download(self):
        vid = self._selected_id()
        row = self._rows_by_id.get(vid) or {}
        url = str(row.get("downloadLink") or "").strip()
        if url.startswith("http"):
            webbrowser.open(url)
        else:
            messagebox.showinfo("Download", "No download link on this row.")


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
    ScrapeGui(root)
    root.mainloop()
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
