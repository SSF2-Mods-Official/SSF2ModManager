#!/usr/bin/env python3
"""
Build a one-shot console script for Project Sandbag playlists.

You run this in YOUR normal Chrome (already logged into Project Sandbag):
  1. python build_playlist_console_script.py
  2. Open https://www.youtube.com in that Chrome
  3. F12 → Console → paste the contents of
       work/youtube-archive/playlists/bulk_add_console.js
     → Enter

No Playwright login. Uses YouTube's own session (no API quota).
"""
from __future__ import annotations

import json
import sys
from collections import defaultdict
from pathlib import Path

from paths_util import PLAYLIST_DIR, PLAYLIST_SYNC, PUBLISH, ensure_dirs

TYPES = ("character", "stage", "pack")
TITLES = {
    "character": "SSF2 Mod Manager — Characters (YouTube Archive)",
    "stage": "SSF2 Mod Manager — Stages (YouTube Archive)",
    "pack": "SSF2 Mod Manager — Packs (YouTube Archive)",
}
DESCS = {
    "character": "Installable character mods from the SSF2 Mod Manager YouTube Archive.",
    "stage": "Installable stage mods from the SSF2 Mod Manager YouTube Archive.",
    "pack": "Installable character/stage packs from the SSF2 Mod Manager YouTube Archive.",
}


def load_ids() -> dict[str, list[str]]:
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

    by = load_ids()
    existing = {}
    if PLAYLIST_SYNC.exists():
        try:
            sync = json.loads(PLAYLIST_SYNC.read_text(encoding="utf-8"))
            existing = {
                mt: (sync.get("playlists") or {}).get(mt, {}).get("id")
                for mt in TYPES
            }
        except Exception:
            pass

    payload = {
        "titles": TITLES,
        "descriptions": DESCS,
        "privacy": "UNLISTED",
        "chunk": 40,
        "ids": {mt: by.get(mt) or [] for mt in TYPES},
        "existingPlaylistIds": existing,
    }

    js = r"""
/* Project Sandbag — bulk playlist fill (paste into youtube.com DevTools console) */
(async () => {
  const CFG = __PAYLOAD__;

  const sleep = (ms) => new Promise((r) => setTimeout(r, ms));
  const cfg = window.ytcfg?.data_ || {};
  const key = cfg.INNERTUBE_API_KEY;
  const context = cfg.INNERTUBE_CONTEXT;
  if (!key || !context) {
    console.error('Open https://www.youtube.com (logged into Project Sandbag) and paste again.');
    return;
  }

  const digPlaylistId = (o) => {
    if (!o || typeof o !== 'object') return null;
    if (typeof o.playlistId === 'string' && o.playlistId.startsWith('PL')) return o.playlistId;
    for (const v of Object.values(o)) {
      const x = digPlaylistId(v);
      if (x) return x;
    }
    return null;
  };

  async function createPlaylist(title, description, privacy) {
    const r = await fetch('/youtubei/v1/playlist/create?key=' + encodeURIComponent(key) + '&prettyPrint=false', {
      method: 'POST',
      credentials: 'include',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ context, title, description, privacyStatus: privacy }),
    });
    const j = await r.json();
    const id = digPlaylistId(j);
    if (!id) throw new Error('create failed: ' + JSON.stringify(j).slice(0, 400));
    return id;
  }

  async function addChunk(playlistId, videoIds) {
    const actions = videoIds.map((id) => ({ action: 'ACTION_ADD_VIDEO', addedVideoId: id }));
    const r = await fetch('/youtubei/v1/browse/edit_playlist?key=' + encodeURIComponent(key) + '&prettyPrint=false', {
      method: 'POST',
      credentials: 'include',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ context, playlistId, actions }),
    });
    if (!r.ok) {
      const t = await r.text();
      throw new Error('HTTP ' + r.status + ' ' + t.slice(0, 300));
    }
  }

  const result = { playlists: {}, added: {}, errors: [] };
  for (const mt of ['character', 'stage', 'pack']) {
    const ids = CFG.ids[mt] || [];
    let pl = (CFG.existingPlaylistIds && CFG.existingPlaylistIds[mt]) || null;
    if (!pl) {
      console.log('[create]', mt, CFG.titles[mt]);
      pl = await createPlaylist(CFG.titles[mt], CFG.descriptions[mt], CFG.privacy);
      await sleep(800);
    }
    result.playlists[mt] = {
      id: pl,
      url: 'https://www.youtube.com/playlist?list=' + pl,
      title: CFG.titles[mt],
    };
    console.log('[playlist]', mt, result.playlists[mt].url);

    let ok = 0;
    for (let i = 0; i < ids.length; i += CFG.chunk) {
      const chunk = ids.slice(i, i + CFG.chunk);
      try {
        await addChunk(pl, chunk);
        ok += chunk.length;
        console.log('[add]', mt, ok + '/' + ids.length);
      } catch (e) {
        console.warn('[chunk fail]', mt, e);
        for (const vid of chunk) {
          try {
            await addChunk(pl, [vid]);
            ok += 1;
          } catch (e2) {
            result.errors.push({ mt, vid, error: String(e2) });
            console.warn('  skip', vid, e2);
          }
          await sleep(200);
        }
      }
      await sleep(500);
    }
    result.added[mt] = ok;
  }

  console.log('%cDONE', 'color:lime;font-size:16px', result);
  console.log('Copy this object if you want to save playlist URLs:', JSON.stringify(result, null, 2));
  return result;
})();
""".replace("__PAYLOAD__", json.dumps(payload, ensure_ascii=False))

    out = PLAYLIST_DIR / "bulk_add_console.js"
    out.write_text(js.strip() + "\n", encoding="utf-8")
    print(f"[ok] wrote {out}")
    for mt in TYPES:
        print(f"  {mt}: {len(by.get(mt) or [])} videos")
    print()
    print("Next:")
    print("  1. Open Chrome where you are already logged into Project Sandbag")
    print("  2. Go to https://www.youtube.com")
    print("  3. F12 → Console")
    print(f"  4. Paste the file contents (or drag-drop the file into Console on some browsers)")
    print(f"     {out}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
