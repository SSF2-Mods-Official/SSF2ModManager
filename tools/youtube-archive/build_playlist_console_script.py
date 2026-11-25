#!/usr/bin/env python3
"""
Build console script: create + fill 3 UNLISTED playlists on the logged-in
www.youtube.com account (your main channel).

  python build_playlist_console_script.py
  → paste on https://www.youtube.com (logged into the account you want)
"""
from __future__ import annotations

import json
import sys
from collections import defaultdict

from paths_util import PLAYLIST_DIR, PUBLISH, ensure_dirs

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
    payload = {
        "titles": TITLES,
        "descriptions": DESCS,
        "privacy": "UNLISTED",
        "chunk": 40,
        "ids": {mt: by.get(mt) or [] for mt in TYPES},
        # optional override: window.__PS_PLAYLISTS = {character:'PLxx',...}
        "existingPlaylistIds": {},
    }

    js = r"""
/* Main-account playlist fill (UNLISTED)
 * Paste on https://www.youtube.com while logged into the account you want.
 * Creates 3 playlists + adds archive videos. Optional:
 *   window.__PS_PLAYLISTS = {character:'PLxx', stage:'PLyy', pack:'PLzz'}
 */
(async () => {
  const CFG = __PAYLOAD__;
  if (window.__PS_PLAYLISTS) {
    Object.assign(CFG.existingPlaylistIds || (CFG.existingPlaylistIds = {}), window.__PS_PLAYLISTS);
  }

  if (!/^(www\.)?youtube\.com$/i.test(location.hostname)) {
    console.error('Open https://www.youtube.com and paste again.');
    return;
  }

  const sleep = (ms) => new Promise((r) => setTimeout(r, ms));
  const yt = window.ytcfg?.data_ || {};
  const key = yt.INNERTUBE_API_KEY;
  const context = yt.INNERTUBE_CONTEXT;
  if (!key || !context) {
    console.error('ytcfg missing — wait for the page to finish loading.');
    return;
  }

  function cookie(name) {
    const m = document.cookie.match(new RegExp('(?:^|; )' + name + '=([^;]*)'));
    return m ? decodeURIComponent(m[1]) : '';
  }
  async function sha1Hex(text) {
    const buf = await crypto.subtle.digest('SHA-1', new TextEncoder().encode(text));
    return [...new Uint8Array(buf)].map((b) => b.toString(16).padStart(2, '0')).join('');
  }
  async function authHeaders() {
    const headers = {
      'Content-Type': 'application/json',
      'X-YouTube-Client-Name': String(yt.INNERTUBE_CONTEXT_CLIENT_NAME ?? '1'),
      'X-YouTube-Client-Version': yt.INNERTUBE_CONTEXT_CLIENT_VERSION || context?.client?.clientVersion || '',
    };
    if (yt.ID_TOKEN) headers['X-Youtube-Identity-Token'] = yt.ID_TOKEN;
    const sapisid = cookie('SAPISID') || cookie('__Secure-3PAPISID');
    if (!sapisid) console.warn('No SAPISID — writes may fail');
    else {
      const ts = Math.floor(Date.now() / 1000);
      headers['Authorization'] = 'SAPISIDHASH ' + ts + '_' + (await sha1Hex(ts + ' ' + sapisid + ' https://www.youtube.com'));
      headers['X-Origin'] = 'https://www.youtube.com';
    }
    return headers;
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
    const headers = await authHeaders();
    const r = await fetch('/youtubei/v1/playlist/create?key=' + encodeURIComponent(key) + '&prettyPrint=false', {
      method: 'POST', credentials: 'include', headers,
      body: JSON.stringify({ context, title, description, privacyStatus: privacy }),
    });
    const text = await r.text();
    let j; try { j = JSON.parse(text); } catch { throw new Error('create HTTP ' + r.status + ' ' + text.slice(0, 200)); }
    if (!r.ok) throw new Error('create HTTP ' + r.status + ' ' + text.slice(0, 300));
    const id = digPlaylistId(j);
    if (!id) throw new Error('create: no playlistId in ' + text.slice(0, 400));
    return id;
  }

  async function addChunk(playlistId, videoIds) {
    const headers = await authHeaders();
    const actions = videoIds.map((id) => ({ action: 'ACTION_ADD_VIDEO', addedVideoId: id }));
    const r = await fetch('/youtubei/v1/browse/edit_playlist?key=' + encodeURIComponent(key) + '&prettyPrint=false', {
      method: 'POST', credentials: 'include', headers,
      body: JSON.stringify({ context, playlistId, actions }),
    });
    const text = await r.text();
    if (!r.ok) throw new Error('HTTP ' + r.status + ' ' + text.slice(0, 300));
    return text;
  }

  async function countPublic(pl) {
    // Same-origin browse
    const headers = await authHeaders();
    const r = await fetch('/youtubei/v1/browse?key=' + encodeURIComponent(key) + '&prettyPrint=false', {
      method: 'POST', credentials: 'include', headers,
      body: JSON.stringify({ context, browseId: 'VL' + pl }),
    });
    const j = await r.json();
    const ids = new Set();
    (function walk(o, d) {
      if (!o || d > 14) return;
      if (Array.isArray(o)) return o.forEach((v) => walk(v, d + 1));
      if (typeof o !== 'object') return;
      if (typeof o.videoId === 'string' && o.videoId.length === 11) ids.add(o.videoId);
      Object.values(o).forEach((v) => walk(v, d + 1));
    })(j, 0);
    return ids.size;
  }

  const result = { playlists: {}, added: {}, errors: [] };
  for (const mt of ['character', 'stage', 'pack']) {
    const ids = CFG.ids[mt] || [];
    let pl = (CFG.existingPlaylistIds && CFG.existingPlaylistIds[mt]) || null;
    if (!pl) {
      console.log('[create]', mt, CFG.titles[mt]);
      pl = await createPlaylist(CFG.titles[mt], CFG.descriptions[mt], CFG.privacy);
      await sleep(700);
    }
    result.playlists[mt] = {
      id: pl,
      url: 'https://www.youtube.com/playlist?list=' + pl,
      title: CFG.titles[mt],
    };
    console.log('[playlist]', mt, result.playlists[mt].url);

    const before = await countPublic(pl);
    console.log('[before]', mt, before);

    let ok = 0;
    let verified = false;
    for (let i = 0; i < ids.length; i += CFG.chunk) {
      const chunk = ids.slice(i, i + CFG.chunk);
      try {
        await addChunk(pl, chunk);
        if (!verified) {
          await sleep(1200);
          const after = await countPublic(pl);
          console.log('[after first chunk]', mt, after);
          if (after <= before) {
            console.error('%cADD DID NOT STICK', 'color:red;font-size:16px', mt, 'before=' + before, 'after=' + after);
            result.errors.push({ mt, error: 'verify_failed', before, after });
            break;
          }
          verified = true;
        }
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
          await sleep(150);
        }
      }
      await sleep(400);
    }
    result.added[mt] = ok;
  }

  console.log('%cDONE', 'color:lime;font-size:16px', result);
  console.log(JSON.stringify(result, null, 2));
  console.log('Copy the playlist URLs above — those are on THIS account.');
  return result;
})();
""".replace("__PAYLOAD__", json.dumps(payload, ensure_ascii=False))

    out = PLAYLIST_DIR / "bulk_add_console.js"
    out.write_text(js.strip() + "\n", encoding="utf-8")
    print(f"[ok] wrote {out}")
    for mt in TYPES:
        print(f"  {mt}: {len(by.get(mt) or [])}")
    print("Paste on https://www.youtube.com (main account).")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
