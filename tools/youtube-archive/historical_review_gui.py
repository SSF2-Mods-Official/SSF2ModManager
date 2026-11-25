#!/usr/bin/env python3
"""
Review historical search results: filterable columns, editable type (autosave).

  python historical_review_gui.py

Types: character | stage | pack | tools (= mod pack/tools) | other
Default: hide rows with no host.
"""
from __future__ import annotations

import atexit
import json
import os
import sys
import threading
import webbrowser
from pathlib import Path
from tkinter import BOTH, END, LEFT, RIGHT, X, Y, BooleanVar, Canvas, StringVar, Tk, Toplevel, ttk
from tkinter import messagebox

import requests

from paths_util import HISTORICAL_RESULTS, WORK, ensure_dirs
from publish_index import is_installable

LOCK_PATH = WORK / "historical_review_gui.lock"

try:
    from PIL import Image, ImageTk
except ImportError:
    Image = None  # type: ignore
    ImageTk = None  # type: ignore

UA = "SSF2ModManager-HistoricalReview/0.1"
THUMB_CACHE = WORK / "cache" / "thumbs"

# Stored modType → UI label
TYPE_LABELS = {
    "character": "character",
    "stage": "stage",
    "pack": "pack",
    "tools": "mod pack/tools",
    "other": "other",
    "re-upload": "re-upload",
}
TYPE_KEYS = list(TYPE_LABELS.keys())
LABEL_TO_TYPE = {v: k for k, v in TYPE_LABELS.items()}

COLS = ("verdict", "type", "link", "host", "date", "title")
COL_HEAD = {
    "verdict": "Result",
    "type": "Type",
    "link": "Link",
    "host": "Host",
    "date": "Uploaded",
    "title": "Title",
}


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


def auto_verdict(row: dict) -> str:
    """Computed PASS/FAIL from link/type (no manual override)."""
    # tools are not "installable" for the live archive yet — still show Working as PASS-ish
    if str(row.get("modType") or "").lower() == "tools":
        st = str(row.get("linkStatus") or "").lower()
        url = str(row.get("downloadLink") or "").strip()
        host = str(row.get("host") or "").lower()
        if st == "working" and url.startswith("http") and host not in ("mega", "other", ""):
            return "PASS"
        return "FAIL"
    return "PASS" if is_installable(row) else "FAIL"


def verdict(row: dict) -> str:
    """Effective result: manualVerdict override wins when set to PASS/FAIL."""
    manual = str(row.get("manualVerdict") or "").upper().strip()
    if manual in ("PASS", "FAIL"):
        return manual
    return auto_verdict(row)


def all_rows(doc: dict) -> list[dict]:
    rows: list[dict] = []
    by = doc.get("byType") or {}
    for mt in TYPE_KEYS:
        for e in by.get(mt) or []:
            if not e.get("id"):
                continue
            d = dict(e)
            d["modType"] = mt if mt != "tools" else str(e.get("modType") or "tools")
            # migrate display
            if str(d.get("modType") or "").lower() in ("mod pack/tools", "modpack_tools", "tool"):
                d["modType"] = "tools"
            d["_verdict"] = verdict(d)
            rows.append(d)
    # also pick up unknown buckets
    for mt, lst in by.items():
        if mt in TYPE_KEYS:
            continue
        for e in lst or []:
            if not e.get("id"):
                continue
            d = dict(e)
            d["_verdict"] = verdict(d)
            rows.append(d)
    rows.sort(
        key=lambda r: (
            str(r.get("uploadDate") or r.get("upload_date") or ""),
            str(r.get("title") or ""),
        )
    )
    return rows


def rebuild_by_type(rows: list[dict]) -> dict:
    by: dict[str, list] = {k: [] for k in TYPE_KEYS}
    for r in rows:
        mt = str(r.get("modType") or "other").lower().strip()
        if mt in ("mod pack/tools", "modpack_tools", "tool"):
            mt = "tools"
        if mt not in by:
            mt = "other"
        clean = {k: v for k, v in r.items() if not str(k).startswith("_")}
        clean["modType"] = mt
        by[mt].append(clean)
    return by


def _tk_scale(root: Tk) -> float:
    try:
        return float(root.call("tk", "scaling"))
    except Exception:
        return 1.33


def fetch_thumb(video_id: str, max_w: int = 640, max_h: int = 360):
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
        img.thumbnail((max_w, max_h))
        return img
    except Exception:
        return None


def apply_review_theme(root: Tk) -> dict:
    """
    clam + pixel fonts for Treeview.

    On high-DPI Windows, Treeview often treats positive font sizes as raw pixels
    (so size=14 → unreadably tiny). Negative sizes are explicit pixel heights.
    """
    import tkinter.font as tkfont

    scale = _tk_scale(root)
    # ~14pt equivalent in device pixels
    item_px = max(28, int(round(13 * scale)))
    head_px = max(24, int(round(12 * scale)))
    row_h = item_px + max(16, int(round(8 * scale)))

    style = ttk.Style(root)
    try:
        style.theme_use("clam")
    except Exception:
        pass

    BG = "#dfe3e8"
    CARD = "#f7f8fa"
    LINE = "#c5ccd4"
    ACCENT = "#0f6e56"
    TEXT = "#1b1f24"

    style.configure(".", background=BG, foreground=TEXT, font=("Segoe UI", 11))
    style.configure("TFrame", background=BG)
    style.configure("Card.TFrame", background=CARD, relief="flat")
    style.configure("TLabel", background=BG, foreground=TEXT, font=("Segoe UI", 11))
    style.configure("Card.TLabel", background=CARD, foreground=TEXT, font=("Segoe UI", 11))
    style.configure("Title.TLabel", background=CARD, foreground=TEXT, font=("Segoe UI", 16, "bold"))
    style.configure("Status.TLabel", background=BG, foreground=TEXT, font=("Segoe UI", 12, "bold"))
    style.configure("Muted.TLabel", background=BG, foreground="#5c6570", font=("Segoe UI", 10))
    style.configure("CardMuted.TLabel", background=CARD, foreground="#5c6570", font=("Segoe UI", 10))
    style.configure("TButton", font=("Segoe UI", 11), padding=(10, 6))
    style.configure("Accent.TButton", font=("Segoe UI", 11, "bold"), padding=(12, 7))
    style.configure("TCheckbutton", background=BG, font=("Segoe UI", 11))
    style.configure("TCombobox", font=("Segoe UI", 11), padding=4)
    style.configure(
        "Treeview",
        font=("Segoe UI", -item_px),
        rowheight=row_h,
        fieldbackground="#ffffff",
        background="#ffffff",
        foreground=TEXT,
        borderwidth=0,
    )
    style.configure(
        "Treeview.Heading",
        font=("Segoe UI", -head_px, "bold"),
        relief="raised",
        background="#eef1f4",
        foreground=TEXT,
        padding=(8, 8),
    )
    style.map(
        "Treeview",
        background=[("selected", ACCENT)],
        foreground=[("selected", "#ffffff")],
    )
    style.map("Treeview.Heading", background=[("active", "#e2e7ec")])

    return {
        "scale": scale,
        "item_px": item_px,
        "head_px": head_px,
        "row_h": row_h,
        "bg": BG,
        "card": CARD,
        "accent": ACCENT,
        "line": LINE,
        "tree_font": tkfont.Font(family="Segoe UI", size=-item_px),
        "head_font": tkfont.Font(family="Segoe UI", size=-head_px, weight="bold"),
    }


class ReviewGui:
    def __init__(self, root: Tk):
        self.root = root
        root.title("SSF2 Historical Results — Review")
        theme = apply_review_theme(root)
        self._theme = theme
        scale = theme["scale"]

        # Use most of the work area (don't cap at 1280 — that's tiny on 4K/350% DPI)
        try:
            _l, _t, ww, wh = windows_work_area()
            gw = max(1100, int(ww * 0.92))
            gh = max(700, int(wh * 0.90))
            root.geometry(f"{gw}x{gh}+{_l + 20}+{_t + 20}")
        except Exception:
            root.geometry("1400x900")
        root.minsize(1000, 640)
        try:
            root.configure(background=theme["bg"])
        except Exception:
            pass

        self.status = StringVar(value="Loading…")
        self.title_text = StringVar(value="")
        self.detail_text = StringVar(value="Select a video")
        self.type_var = StringVar(value="other")
        self.result_var = StringVar(value="FAIL")
        self.hide_empty_host = BooleanVar(value=True)
        self._rows: list[dict] = []
        self._by_id: dict[str, dict] = {}
        self._photo = None
        self._thumb_job = 0
        self._save_job = None
        self._doc: dict = {}
        self._col_filters: dict[str, set[str] | None] = {c: None for c in COLS}
        self._filter_popup: Toplevel | None = None

        # —— Top toolbar ——
        top = ttk.Frame(root, style="TFrame", padding=(14, 10))
        top.pack(fill=X)
        ttk.Label(top, textvariable=self.status, style="Status.TLabel").pack(side=LEFT)
        ttk.Checkbutton(
            top,
            text="Hide empty host",
            variable=self.hide_empty_host,
            command=self.apply_filters,
        ).pack(side=LEFT, padx=(16, 8))
        ttk.Button(top, text="Clear filters", command=self._clear_filters).pack(side=LEFT, padx=4)
        ttk.Button(top, text="Reload", command=self.reload).pack(side=RIGHT, padx=4)
        ttk.Button(top, text="Save now", command=self.save_now, style="Accent.TButton").pack(
            side=RIGHT, padx=4
        )

        ttk.Separator(root, orient="horizontal").pack(fill=X)

        body = ttk.Panedwindow(root, orient="horizontal")
        body.pack(fill=BOTH, expand=True, padx=12, pady=12)

        # —— Detail card (left) ——
        left_wrap = ttk.Frame(body, style="TFrame", padding=0)
        right_wrap = ttk.Frame(body, style="TFrame", padding=0)
        body.add(left_wrap, weight=1)
        body.add(right_wrap, weight=4)

        left = ttk.Frame(left_wrap, style="Card.TFrame", padding=14)
        left.pack(fill=BOTH, expand=True)

        self.preview = ttk.Label(
            left,
            text="No thumbnail",
            anchor="center",
            background="#12151a",
            foreground="#9aa3ad",
            style="Card.TLabel",
        )
        self.preview.pack(fill=X, pady=(0, 12))
        self.preview.bind("<Button-1>", self._open_youtube)

        wrap = max(360, int(scale * 72 * 4.2))
        ttk.Label(left, textvariable=self.title_text, wraplength=wrap, style="Title.TLabel").pack(
            anchor="w", fill=X
        )
        ttk.Label(
            left,
            textvariable=self.detail_text,
            wraplength=wrap,
            justify="left",
            style="Card.TLabel",
        ).pack(anchor="w", fill=X, pady=(8, 0))

        ttk.Separator(left, orient="horizontal").pack(fill=X, pady=14)

        ttk.Label(left, text="Classify", style="CardMuted.TLabel").pack(anchor="w")
        type_row = ttk.Frame(left, style="Card.TFrame")
        type_row.pack(fill=X, pady=(4, 8))
        ttk.Label(type_row, text="Type", style="Card.TLabel").grid(row=0, column=0, sticky="w")
        self.type_box = ttk.Combobox(
            type_row,
            textvariable=self.type_var,
            values=[TYPE_LABELS[k] for k in TYPE_KEYS],
            state="readonly",
            width=18,
        )
        self.type_box.grid(row=1, column=0, sticky="ew", padx=(0, 8), pady=(2, 0))
        self.type_box.bind("<<ComboboxSelected>>", self._on_type_change)

        ttk.Label(type_row, text="Result", style="Card.TLabel").grid(row=0, column=1, sticky="w")
        self.result_box = ttk.Combobox(
            type_row,
            textvariable=self.result_var,
            values=["PASS", "FAIL"],
            state="readonly",
            width=8,
        )
        self.result_box.grid(row=1, column=1, sticky="w", padx=(0, 8), pady=(2, 0))
        self.result_box.bind("<<ComboboxSelected>>", self._on_result_change)
        ttk.Button(type_row, text="Auto", command=self._reset_result_auto).grid(
            row=1, column=2, sticky="w", pady=(2, 0)
        )
        type_row.columnconfigure(0, weight=1)

        btns = ttk.Frame(left, style="Card.TFrame")
        btns.pack(fill=X, pady=(4, 0))
        ttk.Button(btns, text="Open YouTube", command=self._open_youtube).pack(fill=X, pady=2)
        ttk.Button(btns, text="Open download", command=self._open_download).pack(fill=X, pady=2)
        ttk.Button(
            btns, text="Mark PASS  (P)", command=lambda: self._set_result("PASS"), style="Accent.TButton"
        ).pack(fill=X, pady=(8, 2))
        ttk.Button(btns, text="Mark FAIL  (F)", command=lambda: self._set_result("FAIL")).pack(
            fill=X, pady=2
        )

        ttk.Label(
            left,
            text="Keys: 1–5 type · P/F result · A auto · header ▼ filter",
            style="CardMuted.TLabel",
        ).pack(anchor="w", pady=(14, 0))

        # —— Table (right) ——
        right = ttk.Frame(right_wrap, style="Card.TFrame", padding=12)
        right.pack(fill=BOTH, expand=True)

        head = ttk.Frame(right, style="Card.TFrame")
        head.pack(fill=X, pady=(0, 8))
        ttk.Label(head, text="Results", style="Title.TLabel").pack(side=LEFT)
        ttk.Label(
            head,
            text="Click column ▼ to filter · Shift+click to sort",
            style="CardMuted.TLabel",
        ).pack(side=LEFT, padx=12)

        tree_frame = ttk.Frame(right, style="Card.TFrame")
        tree_frame.pack(fill=BOTH, expand=True)
        self.tree = ttk.Treeview(
            tree_frame,
            columns=COLS,
            show="headings",
            selectmode="browse",
        )
        for c in COLS:
            self.tree.heading(c, text=self._heading_text(c), command=lambda col=c: self._on_heading(col))
        # widths in device pixels (matched to readable row text)
        px = max(1.0, scale)
        self.tree.column("verdict", width=int(70 * px), anchor="center", minwidth=int(50 * px))
        self.tree.column("type", width=int(100 * px), anchor="center", minwidth=int(70 * px))
        self.tree.column("link", width=int(85 * px), anchor="center", minwidth=int(60 * px))
        self.tree.column("host", width=int(85 * px), anchor="center", minwidth=int(60 * px))
        self.tree.column("date", width=int(95 * px), anchor="center", minwidth=int(70 * px))
        self.tree.column("title", width=int(420 * px), anchor="w", minwidth=int(180 * px))
        sy = ttk.Scrollbar(tree_frame, orient="vertical", command=self.tree.yview)
        self.tree.configure(yscrollcommand=sy.set)
        self.tree.pack(side=LEFT, fill=BOTH, expand=True)
        sy.pack(side=RIGHT, fill=Y)
        self.tree.tag_configure("PASS", foreground="#0a7a2f")
        self.tree.tag_configure("FAIL", foreground="#a11818")
        self.tree.bind("<<TreeviewSelect>>", self._on_select)
        self.tree.bind("<Double-1>", self._open_youtube)
        self._sort_col = "date"
        self._sort_rev = False
        self._shift_down = False
        root.bind("<Shift_L>", lambda e: setattr(self, "_shift_down", True))
        root.bind("<KeyRelease-Shift_L>", lambda e: setattr(self, "_shift_down", False))
        root.bind("<Shift_R>", lambda e: setattr(self, "_shift_down", True))
        root.bind("<KeyRelease-Shift_R>", lambda e: setattr(self, "_shift_down", False))

        root.bind("1", lambda e: self._hotkey_type("character"))
        root.bind("2", lambda e: self._hotkey_type("stage"))
        root.bind("3", lambda e: self._hotkey_type("pack"))
        root.bind("4", lambda e: self._hotkey_type("tools"))
        root.bind("5", lambda e: self._hotkey_type("other"))
        root.bind("p", lambda e: self._set_result("PASS"))
        root.bind("P", lambda e: self._set_result("PASS"))
        root.bind("f", lambda e: self._set_result("FAIL"))
        root.bind("F", lambda e: self._set_result("FAIL"))
        root.bind("a", lambda e: self._reset_result_auto())
        root.bind("A", lambda e: self._reset_result_auto())

        # After layout, pull sash so detail is ~28% width
        def _place_sash():
            try:
                body.update_idletasks()
                w = body.winfo_width()
                if w > 100:
                    body.sashpos(0, int(w * 0.28))
            except Exception:
                pass

        root.after(200, _place_sash)
        self.reload()

    def reload(self) -> None:
        ensure_dirs()
        self._doc = load_json(HISTORICAL_RESULTS, {"byType": {}})
        self._rows = all_rows(self._doc)
        self._by_id = {r["id"]: r for r in self._rows}
        self.apply_filters()

    def _heading_text(self, col: str) -> str:
        mark = " ▼●" if self._col_filters.get(col) is not None else " ▼"
        return COL_HEAD[col] + mark

    def _refresh_headings(self) -> None:
        for c in COLS:
            self.tree.heading(c, text=self._heading_text(c), command=lambda col=c: self._on_heading(col))

    def _clear_filters(self) -> None:
        self._col_filters = {c: None for c in COLS}
        self._refresh_headings()
        self.apply_filters()

    def _col_cell(self, r: dict, col: str) -> str:
        if col == "verdict":
            return str(r.get("_verdict") or verdict(r))
        if col == "type":
            mt = str(r.get("modType") or "other")
            return TYPE_LABELS.get(mt, mt)
        if col == "link":
            return str(r.get("linkStatus") or "") or "(blank)"
        if col == "host":
            return str(r.get("host") or "").strip() or "(blank)"
        if col == "date":
            return str(r.get("uploadDate") or r.get("upload_date") or "") or "(blank)"
        return str(r.get("title") or r.get("id") or "")

    def _row_values(self, r: dict) -> tuple:
        return (
            self._col_cell(r, "verdict"),
            self._col_cell(r, "type"),
            str(r.get("linkStatus") or ""),
            str(r.get("host") or ""),
            str(r.get("uploadDate") or r.get("upload_date") or ""),
            str(r.get("title") or r.get("id") or "")[:140],
        )

    def _passes_filters(self, r: dict, skip_col: str | None = None) -> bool:
        if self.hide_empty_host.get() and not str(r.get("host") or "").strip():
            return False
        for c, allowed in self._col_filters.items():
            if skip_col and c == skip_col:
                continue
            if allowed is None:
                continue
            if self._col_cell(r, c) not in allowed:
                return False
        return True

    def _on_heading(self, col: str) -> None:
        if self._shift_down:
            self._sort_by(col)
            return
        self._open_excel_filter(col)

    def _sort_by(self, col: str) -> None:
        if self._sort_col == col:
            self._sort_rev = not self._sort_rev
        else:
            self._sort_col = col
            self._sort_rev = False
        self.apply_filters()

    def _open_excel_filter(self, col: str) -> None:
        if self._filter_popup is not None:
            try:
                self._filter_popup.destroy()
            except Exception:
                pass
            self._filter_popup = None

        # Unique values from rows that pass other filters (Excel cascading)
        base = [r for r in self._rows if self._passes_filters(r, skip_col=col)]
        uniques = sorted({self._col_cell(r, col) for r in base}, key=lambda s: s.lower())
        current = self._col_filters.get(col)

        pop = Toplevel(self.root)
        self._filter_popup = pop
        pop.title(f"Filter — {COL_HEAD[col]}")
        pop.transient(self.root)
        pop.resizable(True, True)
        pop.geometry("320x420")
        # Park near mouse
        try:
            pop.geometry(f"+{self.root.winfo_pointerx()}+{self.root.winfo_pointery()}")
        except Exception:
            pass

        ttk.Label(pop, text=COL_HEAD[col], font=("Segoe UI", 10, "bold")).pack(anchor="w", padx=8, pady=(8, 2))

        sort_row = ttk.Frame(pop)
        sort_row.pack(fill=X, padx=8, pady=2)
        ttk.Button(sort_row, text="Sort A → Z", command=lambda: (self._sort_set(col, False), pop.destroy())).pack(
            side=LEFT, padx=2
        )
        ttk.Button(sort_row, text="Sort Z → A", command=lambda: (self._sort_set(col, True), pop.destroy())).pack(
            side=LEFT, padx=2
        )

        search_var = StringVar(value="")
        ttk.Label(pop, text="Search:").pack(anchor="w", padx=8)
        search_e = ttk.Entry(pop, textvariable=search_var)
        search_e.pack(fill=X, padx=8, pady=2)
        search_e.focus_set()

        # Select-all + checklist
        list_frame = ttk.Frame(pop)
        list_frame.pack(fill=BOTH, expand=True, padx=8, pady=4)
        cv = Canvas(list_frame, highlightthickness=0, height=240)
        sb = ttk.Scrollbar(list_frame, orient="vertical", command=cv.yview)
        inner = ttk.Frame(cv)
        inner.bind("<Configure>", lambda e: cv.configure(scrollregion=cv.bbox("all")))
        cv.create_window((0, 0), window=inner, anchor="nw")
        cv.configure(yscrollcommand=sb.set)
        cv.pack(side=LEFT, fill=BOTH, expand=True)
        sb.pack(side=RIGHT, fill=Y)

        check_vars: dict[str, BooleanVar] = {}
        # Default: if no filter, all checked; else only allowed checked
        def rebuild_checks(*_a):
            for w in inner.winfo_children():
                w.destroy()
            check_vars.clear()
            q = (search_var.get() or "").strip().lower()
            shown = [u for u in uniques if not q or q in u.lower()]
            # Cap huge title lists for UI snappiness
            capped = shown[:500]
            for val in capped:
                on = current is None or val in current
                bv = BooleanVar(value=on)
                check_vars[val] = bv
                label = val if len(val) <= 60 else val[:57] + "…"
                ttk.Checkbutton(inner, text=label, variable=bv).pack(anchor="w")
            if len(shown) > 500:
                ttk.Label(inner, text=f"…and {len(shown) - 500} more — narrow search", foreground="#888").pack(
                    anchor="w"
                )

        search_var.trace_add("write", rebuild_checks)
        rebuild_checks()

        def select_all(state: bool):
            for bv in check_vars.values():
                bv.set(state)

        sel_row = ttk.Frame(pop)
        sel_row.pack(fill=X, padx=8)
        ttk.Button(sel_row, text="Select all", command=lambda: select_all(True)).pack(side=LEFT, padx=2)
        ttk.Button(sel_row, text="Clear", command=lambda: select_all(False)).pack(side=LEFT, padx=2)

        def apply_ok():
            # Merge: values not shown (filtered out of search) keep previous state
            chosen = {v for v, bv in check_vars.items() if bv.get()}
            if current is not None and (search_var.get() or "").strip():
                # keep previously selected values that are hidden by search
                q = (search_var.get() or "").strip().lower()
                for u in uniques:
                    if q and q not in u.lower() and u in current:
                        chosen.add(u)
            if not chosen:
                messagebox.showwarning("Filter", "Select at least one value.", parent=pop)
                return
            if chosen == set(uniques):
                self._col_filters[col] = None
            else:
                self._col_filters[col] = chosen
            self._refresh_headings()
            self.apply_filters()
            pop.destroy()
            self._filter_popup = None

        def clear_col():
            self._col_filters[col] = None
            self._refresh_headings()
            self.apply_filters()
            pop.destroy()
            self._filter_popup = None

        btn = ttk.Frame(pop)
        btn.pack(fill=X, padx=8, pady=8)
        ttk.Button(btn, text="OK", command=apply_ok).pack(side=RIGHT, padx=2)
        ttk.Button(btn, text="Cancel", command=pop.destroy).pack(side=RIGHT, padx=2)
        ttk.Button(btn, text="Clear filter", command=clear_col).pack(side=LEFT, padx=2)

        pop.bind("<Return>", lambda e: apply_ok())
        pop.bind("<Escape>", lambda e: pop.destroy())
        pop.protocol("WM_DELETE_WINDOW", pop.destroy)

    def _sort_set(self, col: str, reverse: bool) -> None:
        self._sort_col = col
        self._sort_rev = reverse
        self.apply_filters()

    def apply_filters(self) -> None:
        selected = self._selected_id()
        filtered = [r for r in self._rows if self._passes_filters(r)]
        col = self._sort_col
        rev = self._sort_rev

        def key(r: dict):
            return self._col_cell(r, col).lower()

        filtered.sort(key=key, reverse=rev)

        self.tree.delete(*self.tree.get_children())
        for r in filtered:
            v = r.get("_verdict") or verdict(r)
            self.tree.insert("", END, iid=r["id"], values=self._row_values(r), tags=(v,))

        n_filt = sum(1 for f in self._col_filters.values() if f is not None)
        passes = sum(1 for r in filtered if (r.get("_verdict") or verdict(r)) == "PASS")
        self.status.set(
            f"Showing {len(filtered)} / {len(self._rows)}  ·  PASS {passes}  ·  "
            f"filters={n_filt}  ·  "
            f"char={sum(1 for r in self._rows if r.get('modType')=='character')} "
            f"stage={sum(1 for r in self._rows if r.get('modType')=='stage')} "
            f"pack={sum(1 for r in self._rows if r.get('modType')=='pack')} "
            f"tools={sum(1 for r in self._rows if r.get('modType')=='tools')} "
            f"other={sum(1 for r in self._rows if r.get('modType')=='other')}"
        )
        if selected and self.tree.exists(selected):
            self._select_id(selected)
        elif filtered:
            self._select_id(filtered[0]["id"])


    def _selected_id(self) -> str:
        sel = self.tree.selection()
        return sel[0] if sel else ""

    def _select_id(self, vid: str) -> None:
        if not vid or vid not in self._by_id:
            return
        try:
            self.tree.selection_set(vid)
            self.tree.see(vid)
            self._show_row(self._by_id[vid])
        except Exception:
            pass

    def _on_select(self, _evt=None) -> None:
        vid = self._selected_id()
        if vid and vid in self._by_id:
            self._show_row(self._by_id[vid])

    def _show_row(self, row: dict) -> None:
        vid = row["id"]
        self.title_text.set(str(row.get("title") or vid))
        mt = str(row.get("modType") or "other")
        self.type_var.set(TYPE_LABELS.get(mt, mt))
        v = verdict(row)
        row["_verdict"] = v
        self.result_var.set(v)
        manual = str(row.get("manualVerdict") or "").upper() in ("PASS", "FAIL")
        auto = auto_verdict(row)
        flag = "  (manual)" if manual else f"  (auto={auto})"
        self.detail_text.set(
            f"{v}{flag}  ·  {TYPE_LABELS.get(mt, mt)}  ·  {row.get('linkStatus') or '?'}\n"
            f"by {row.get('creator') or '?'}  ·  {row.get('uploadDate') or '?'}\n"
            f"{row.get('host') or '—'}  {row.get('downloadLink') or ''}\n"
            f"{(row.get('descriptionSummary') or '')[:280]}"
        )
        self._thumb_job += 1
        job = self._thumb_job

        scale = self._theme.get("scale", 1.33)
        tw, th = int(320 * scale), int(180 * scale)

        def work():
            img = fetch_thumb(vid, max_w=tw, max_h=th)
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

    def _hotkey_type(self, mt: str) -> None:
        if not self._selected_id():
            return
        self.type_var.set(TYPE_LABELS[mt])
        self._on_type_change()

    def _set_result(self, value: str) -> None:
        if not self._selected_id():
            return
        self.result_var.set(value)
        self._on_result_change()

    def _on_result_change(self, _evt=None) -> None:
        vid = self._selected_id()
        if not vid or vid not in self._by_id:
            return
        value = str(self.result_var.get() or "").upper().strip()
        if value not in ("PASS", "FAIL"):
            return
        row = self._by_id[vid]
        row["manualVerdict"] = value
        row["_verdict"] = value
        if self.tree.exists(vid):
            self.tree.item(vid, values=self._row_values(row), tags=(value,))
        self._show_row(row)
        self._schedule_save()

    def _reset_result_auto(self) -> None:
        vid = self._selected_id()
        if not vid or vid not in self._by_id:
            return
        row = self._by_id[vid]
        row.pop("manualVerdict", None)
        row["_verdict"] = auto_verdict(row)
        self.result_var.set(row["_verdict"])
        if self.tree.exists(vid):
            self.tree.item(vid, values=self._row_values(row), tags=(row["_verdict"],))
        self._show_row(row)
        self._schedule_save()

    def _on_type_change(self, _evt=None) -> None:
        vid = self._selected_id()
        if not vid or vid not in self._by_id:
            return
        label = self.type_var.get()
        mt = LABEL_TO_TYPE.get(label, "other")
        row = self._by_id[vid]
        if str(row.get("modType") or "") == mt:
            return
        row["modType"] = mt
        row["_verdict"] = verdict(row)
        if self.tree.exists(vid):
            self.tree.item(vid, values=self._row_values(row), tags=(row["_verdict"],))
        self._show_row(row)
        self._schedule_save()
        self.status.set(self.status.get().split("  ·  ")[0] + f"  ·  saved type→{TYPE_LABELS[mt]} (pending)")

    def _schedule_save(self) -> None:
        if self._save_job is not None:
            self.root.after_cancel(self._save_job)
        self._save_job = self.root.after(400, self.save_now)

    def save_now(self) -> None:
        self._save_job = None
        by = rebuild_by_type(list(self._by_id.values()))
        self._doc["byType"] = by
        self._doc["counts"] = {k: len(by.get(k) or []) for k in TYPE_KEYS}
        seen = sorted({r["id"] for r in self._by_id.values()} | set(self._doc.get("seen") or []))
        self._doc["seen"] = seen
        save_json(HISTORICAL_RESULTS, self._doc)
        self._rows = all_rows(self._doc)
        self._by_id = {r["id"]: r for r in self._rows}
        # refresh counts in status without rebuilding tree selection
        n_show = len(self.tree.get_children())
        self.status.set(
            f"Showing {n_show} / {len(self._rows)}  ·  saved  ·  "
            f"char={self._doc['counts'].get('character', 0)} "
            f"stage={self._doc['counts'].get('stage', 0)} "
            f"pack={self._doc['counts'].get('pack', 0)} "
            f"tools={self._doc['counts'].get('tools', 0)} "
            f"other={self._doc['counts'].get('other', 0)}"
        )

    def _open_youtube(self, _evt=None) -> None:
        vid = self._selected_id()
        if not vid:
            return
        row = self._by_id.get(vid) or {}
        webbrowser.open(str(row.get("youtubeUrl") or f"https://www.youtube.com/watch?v={vid}"))

    def _open_download(self) -> None:
        vid = self._selected_id()
        row = self._by_id.get(vid) or {}
        url = str(row.get("downloadLink") or "").strip()
        if url.startswith("http"):
            webbrowser.open(url)
        else:
            messagebox.showinfo("Download", "No download link on this row.")


def _pid_alive(pid: int) -> bool:
    if pid <= 0:
        return False
    try:
        os.kill(pid, 0)
    except OSError:
        return False
    except SystemError:
        return False
    return True


def _kill_other_review_guis() -> None:
    """Ensure only this process will run historical_review_gui.py."""
    me = os.getpid()
    marker = "historical_review_gui"
    if sys.platform != "win32":
        return
    try:
        import subprocess

        out = subprocess.check_output(
            [
                "powershell",
                "-NoProfile",
                "-Command",
                "Get-CimInstance Win32_Process -Filter \"Name='python.exe'\" | "
                "Select-Object ProcessId,CommandLine | ConvertTo-Json -Compress",
            ],
            text=True,
            encoding="utf-8",
            errors="replace",
        )
        import json as _json

        data = _json.loads(out or "null")
        if data is None:
            rows = []
        elif isinstance(data, dict):
            rows = [data]
        else:
            rows = list(data)
        for row in rows:
            cmd = str(row.get("CommandLine") or "")
            pid = int(row.get("ProcessId") or 0)
            if pid and pid != me and marker in cmd:
                subprocess.run(
                    ["taskkill", "/F", "/PID", str(pid)],
                    capture_output=True,
                    check=False,
                )
    except Exception:
        pass


def acquire_single_instance() -> bool:
    """Kill prior GUI copies, then take the lock file. Returns False if lock stolen mid-start."""
    ensure_dirs()
    _kill_other_review_guis()
    me = os.getpid()
    if LOCK_PATH.exists():
        try:
            old = int((LOCK_PATH.read_text(encoding="utf-8") or "0").strip() or "0")
        except Exception:
            old = 0
        if old and old != me and _pid_alive(old):
            import subprocess

            subprocess.run(
                ["taskkill", "/F", "/PID", str(old)],
                capture_output=True,
                check=False,
            )
    LOCK_PATH.write_text(str(me), encoding="utf-8")

    def _release():
        try:
            if LOCK_PATH.exists() and LOCK_PATH.read_text(encoding="utf-8").strip() == str(me):
                LOCK_PATH.unlink(missing_ok=True)
        except Exception:
            pass

    atexit.register(_release)
    return True


def windows_work_area() -> tuple[int, int, int, int]:
    """Return (left, top, width, height) of the usable desktop (excludes taskbar)."""
    import ctypes
    from ctypes import wintypes

    class RECT(ctypes.Structure):
        _fields_ = [
            ("left", wintypes.LONG),
            ("top", wintypes.LONG),
            ("right", wintypes.LONG),
            ("bottom", wintypes.LONG),
        ]

    rect = RECT()
    SPI_GETWORKAREA = 0x0030
    if not ctypes.windll.user32.SystemParametersInfoW(SPI_GETWORKAREA, 0, ctypes.byref(rect), 0):
        # fallback: full screen
        w = ctypes.windll.user32.GetSystemMetrics(0)
        h = ctypes.windll.user32.GetSystemMetrics(1)
        return 0, 0, w, h
    return rect.left, rect.top, rect.right - rect.left, rect.bottom - rect.top


def set_dpi_awareness() -> None:
    """Call before creating Tk so Windows reports real DPI (needed on 200%+ displays)."""
    if sys.platform != "win32":
        return
    import ctypes

    try:
        ctypes.windll.shcore.SetProcessDpiAwareness(2)  # PER_MONITOR_AWARE_V2
    except Exception:
        try:
            ctypes.windll.user32.SetProcessDPIAware()
        except Exception:
            pass


def bind_workarea_maximize(root: Tk) -> None:
    """Keep the window inside the Windows work area so maximize isn't clipped by the taskbar."""
    if sys.platform != "win32":
        return

    prev = {"geom": None}
    busy = {"on": False}

    def work() -> tuple[int, int, int, int]:
        return windows_work_area()

    def apply_maxsize() -> None:
        try:
            _l, _t, w, h = work()
            root.maxsize(max(640, w), max(480, h))
        except Exception:
            pass

    def clamp(_event=None):
        if busy["on"]:
            return
        try:
            state = str(root.state())
        except Exception:
            return
        if state != "zoomed":
            return
        busy["on"] = True
        try:
            l, t, w, h = work()
            root.maxsize(max(640, w), max(480, h))
            # Remember pre-maximize size once, then fill the work area (not the full screen).
            if prev["geom"] is None:
                try:
                    prev["geom"] = root.geometry()
                except Exception:
                    prev["geom"] = "1280x760+80+80"
            root.state("normal")
            root.geometry(f"{w}x{h}+{l}+{t}")
            root._ssf2_work_filled = True  # type: ignore[attr-defined]
        except Exception:
            pass
        finally:
            busy["on"] = False

    def on_configure(event):
        if event.widget is not root:
            return
        apply_maxsize()
        # Title-bar restore after our fake-maximize: if user shrinks, clear flag
        try:
            if getattr(root, "_ssf2_work_filled", False) and str(root.state()) == "normal":
                l, t, w, h = work()
                # If clearly smaller than work area, treat as restored
                if root.winfo_width() < w - 40 or root.winfo_height() < h - 40:
                    root._ssf2_work_filled = False  # type: ignore[attr-defined]
                    prev["geom"] = None
        except Exception:
            pass
        root.after(60, clamp)

    apply_maxsize()
    root.bind("<Map>", lambda e: root.after(40, clamp) if e.widget is root else None)
    root.bind("<Configure>", on_configure)


def main() -> int:
    # Must run before Tk() — display is high-DPI (~350%); forcing scaling 1.25 made text tiny.
    set_dpi_awareness()
    ensure_dirs()
    if not acquire_single_instance():
        return 1
    if Image is None:
        messagebox.showerror("Missing Pillow", "pip install Pillow")
        return 1
    if not HISTORICAL_RESULTS.exists():
        messagebox.showerror("Missing results", f"No {HISTORICAL_RESULTS}")
        return 1
    root = Tk()
    root.title("SSF2 Historical Results — Review")
    try:
        root.attributes("-topmost", True)
        root.after(400, lambda: root.attributes("-topmost", False))
        root.lift()
        root.focus_force()
    except Exception:
        pass
    bind_workarea_maximize(root)
    # Theme + Treeview pixel fonts applied inside ReviewGui (do not force tk scaling).
    ReviewGui(root)
    root.mainloop()
    return 0


if __name__ == "__main__":
    raise SystemExit(main())

