#!/usr/bin/env python3
"""
Bulk-add archive videos to Project Sandbag playlists using your logged-in
YouTube session (Studio / innertube) — no Cloud API daily quota.

  python youtube_playlists_bulk.py

1. A Chromium window opens (profile saved under work/youtube-archive/yt-chrome-profile).
2. Sign in as Project Sandbag if needed, then press Enter in this terminal.
3. Script creates three playlists (if needed) and adds all character/stage/pack IDs
   in chunks of 50.

Resumable via playlist_sync.json (same file as youtube_playlists.py).
"""
from __future__ import annotations

import json
import sys
import time
from collections import defaultdict
from pathlib import Path

from paths_util import PLAYLIST_SYNC, PUBLISH, WORK, ensure_dirs

TYPES = ("character", "stage", "pack")
DEFAULT_TITLES = {
    "character": "SSF2 Mod Manager — Characters (YouTube Archive)",
    "stage": "SSF2 Mod Manager — Stages (YouTube Archive)",
    "pack": "SSF2 Mod Manager — Packs (YouTube Archive)",
}
DEFAULT_DESCS = {
    "character": "Installable character mods from the SSF2 Mod Manager YouTube Archive.",
    "stage": "Installable stage mods from the SSF2 Mod Manager YouTube Archive.",
    "pack": "Installable character/stage packs from the SSF2 Mod Manager YouTube Archive.",
}
PROFILE = WORK / "yt-chrome-profile"
CHUNK = 40


def load_sync() -> dict:
    if PLAYLIST_SYNC.exists():
        return json.loads(PLAYLIST_SYNC.read_text(encoding="utf-8"))
    return {"playlists": {}, "added": {"character": [], "stage": [], "pack": []}}


def save_sync(data: dict) -> None:
    PLAYLIST_SYNC.parent.mkdir(parents=True, exist_ok=True)
    PLAYLIST_SYNC.write_text(json.dumps(data, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")


def load_by_type() -> dict[str, list[str]]:
    doc = json.loads(PUBLISH.read_text(encoding="utf-8"))
    by: dict[str, list[str]] = defaultdict(list)
    seen: dict[str, set[str]] = defaultdict(set)
    for e in doc.get("entries") or []:
        mt = str(e.get("modType") or "").lower().strip()
        vid = str(e.get("youtubeId") or e.get("id") or "").strip()
        if mt not in TYPES or not vid or vid in seen[mt]:
            continue
        seen[mt].add(vid)
        by[mt].append(vid)
    return by


def main() -> int:
    ensure_dirs()
    if not PUBLISH.exists():
        print(f"[err] missing {PUBLISH}", file=sys.stderr)
        return 1

    try:
        from playwright.sync_api import sync_playwright
    except ImportError:
        print("[err] pip install playwright && playwright install chromium", file=sys.stderr)
        return 1

    by = load_by_type()
    sync = load_sync()
    privacy = "UNLISTED"

    print("[bulk] Launching Chrome (maximized)…")
    print("[bulk] Look for a full Chrome window — Google sign-in should load.")

    def wait_for_login_click():
        """Always-on-top Continue button — does not cover the whole screen."""
        try:
            import tkinter as tk

            root = tk.Tk()
            root.title("Project Sandbag playlists")
            root.attributes("-topmost", True)
            root.geometry("420x160+40+40")
            tk.Label(
                root,
                text=(
                    "1. Use the big Chrome window (not this box).\n"
                    "2. Sign into the Project Sandbag YouTube account.\n"
                    "3. When you see YouTube Home logged in, click Continue."
                ),
                justify="left",
                padx=12,
                pady=12,
            ).pack(fill="both", expand=True)
            done = {"ok": False}

            def on_ok():
                done["ok"] = True
                root.destroy()

            tk.Button(root, text="Continue — I'm logged in", command=on_ok, height=2).pack(
                fill="x", padx=12, pady=8
            )
            root.mainloop()
            return done["ok"]
        except Exception:
            input("[bulk] Press Enter once logged in as Project Sandbag… ")
            return True

    with sync_playwright() as p:
        # Prefer installed Google Chrome — sign-in UI is clearer than bundled Chromium.
        launch_kwargs = dict(
            user_data_dir=str(PROFILE),
            headless=False,
            args=[
                "--disable-blink-features=AutomationControlled",
                "--start-maximized",
            ],
            no_viewport=True,
        )
        try:
            context = p.chromium.launch_persistent_context(channel="chrome", **launch_kwargs)
            print("[bulk] using installed Google Chrome")
        except Exception as err:
            print(f"[bulk] Chrome channel unavailable ({err}); falling back to Chromium")
            context = p.chromium.launch_persistent_context(**launch_kwargs)

        page = context.pages[0] if context.pages else context.new_page()
        try:
            page.bring_to_front()
        except Exception:
            pass
        # Direct sign-in for YouTube (easier than hunting the avatar button)
        page.goto(
            "https://accounts.google.com/ServiceLogin?service=youtube&uilel=3&passive=true"
            "&continue=https%3A%2F%2Fwww.youtube.com%2F&hl=en",
            wait_until="domcontentloaded",
        )
        try:
            # Nudge OS focus (Windows)
            page.evaluate("window.moveTo(0,0); window.resizeTo(screen.availWidth, screen.availHeight);")
        except Exception:
            pass

        wait_for_login_click()

        # Land on YouTube so ytcfg exists for playlist API calls
        page.goto("https://www.youtube.com/", wait_until="domcontentloaded")
        page.wait_for_timeout(2000)

        for mt in TYPES:
            ids = by.get(mt) or []
            pl = (sync.get("playlists") or {}).get(mt) or {}
            pl_id = pl.get("id")
            if not pl_id:
                print(f"[bulk] creating playlist: {DEFAULT_TITLES[mt]}")
                pl_id = page.evaluate(
                    """async ([title, description, privacy]) => {
                      const cfg = window.ytcfg.data_ || {};
                      const key = cfg.INNERTUBE_API_KEY;
                      const context = cfg.INNERTUBE_CONTEXT;
                      if (!key || !context) throw new Error('ytcfg missing — stay on youtube.com');
                      const r = await fetch('/youtubei/v1/playlist/create?key=' + encodeURIComponent(key) + '&prettyPrint=false', {
                        method: 'POST', credentials: 'include',
                        headers: { 'Content-Type': 'application/json' },
                        body: JSON.stringify({ context, title, description, privacyStatus: privacy })
                      });
                      const j = await r.json();
                      const dig = (o) => {
                        if (!o || typeof o !== 'object') return null;
                        if (typeof o.playlistId === 'string' && o.playlistId.startsWith('PL')) return o.playlistId;
                        for (const v of Object.values(o)) { const x = dig(v); if (x) return x; }
                        return null;
                      };
                      const found = dig(j);
                      if (!found) throw new Error('create failed: ' + JSON.stringify(j).slice(0, 500));
                      return found;
                    }""",
                    [DEFAULT_TITLES[mt], DEFAULT_DESCS[mt], privacy],
                )
                sync.setdefault("playlists", {})[mt] = {
                    "id": pl_id,
                    "title": DEFAULT_TITLES[mt],
                    "url": f"https://www.youtube.com/playlist?list={pl_id}",
                    "privacy": privacy.lower(),
                }
                save_sync(sync)
                print(f"  → {sync['playlists'][mt]['url']}")
            else:
                print(f"[bulk] using existing {mt} playlist {pl_id}")

            already = set(sync.setdefault("added", {}).setdefault(mt, []))
            pending = [v for v in ids if v not in already]
            print(f"[bulk] {mt}: {len(already)} done, {len(pending)} to add")

            for i in range(0, len(pending), CHUNK):
                chunk = pending[i : i + CHUNK]
                try:
                    page.evaluate(
                        """async ({ playlistId, videoIds }) => {
                          const cfg = window.ytcfg.data_ || {};
                          const key = cfg.INNERTUBE_API_KEY;
                          const context = cfg.INNERTUBE_CONTEXT;
                          if (!key || !context) throw new Error('ytcfg missing');
                          const actions = videoIds.map((id) => ({ action: 'ACTION_ADD_VIDEO', addedVideoId: id }));
                          const r = await fetch('/youtubei/v1/browse/edit_playlist?key=' + encodeURIComponent(key) + '&prettyPrint=false', {
                            method: 'POST', credentials: 'include',
                            headers: { 'Content-Type': 'application/json' },
                            body: JSON.stringify({ context, playlistId, actions })
                          });
                          const text = await r.text();
                          if (!r.ok) throw new Error('HTTP ' + r.status + ' ' + text.slice(0, 400));
                          return true;
                        }""",
                        {"playlistId": pl_id, "videoIds": chunk},
                    )
                    already.update(chunk)
                    sync["added"][mt] = sorted(already)
                    save_sync(sync)
                    print(f"  + {mt} {len(already)}/{len(ids)} (+{len(chunk)})")
                except Exception as err:
                    print(f"  [warn] chunk failed: {err}")
                    # try one-by-one for this chunk
                    for vid in chunk:
                        try:
                            page.evaluate(
                                """async ({ playlistId, videoIds }) => {
                                  const cfg = window.ytcfg.data_ || {};
                                  const key = cfg.INNERTUBE_API_KEY;
                                  const context = cfg.INNERTUBE_CONTEXT;
                                  const actions = videoIds.map((id) => ({ action: 'ACTION_ADD_VIDEO', addedVideoId: id }));
                                  const r = await fetch('/youtubei/v1/browse/edit_playlist?key=' + encodeURIComponent(key) + '&prettyPrint=false', {
                                    method: 'POST', credentials: 'include',
                                    headers: { 'Content-Type': 'application/json' },
                                    body: JSON.stringify({ context, playlistId, actions })
                                  });
                                  if (!r.ok) throw new Error(await r.text());
                                  return true;
                                }""",
                                {"playlistId": pl_id, "videoIds": [vid]},
                            )
                            already.add(vid)
                            sync["added"][mt] = sorted(already)
                            print(f"    + {vid}")
                        except Exception as e2:
                            print(f"    skip {vid}: {e2}")
                    save_sync(sync)
                time.sleep(0.6)

        print("[ok] bulk add finished")
        for mt in TYPES:
            pl = (sync.get("playlists") or {}).get(mt) or {}
            print(f"  {mt}: {len(sync.get('added', {}).get(mt) or [])}/{len(by.get(mt) or [])}  {pl.get('url')}")
        print("[bulk] Done — you can close the browser window.")
        try:
            import tkinter as tk
            from tkinter import messagebox

            root = tk.Tk()
            root.withdraw()
            messagebox.showinfo("Project Sandbag playlists", "Playlist fill finished. Check status in the terminal.")
            root.destroy()
        except Exception:
            pass
        context.close()
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
