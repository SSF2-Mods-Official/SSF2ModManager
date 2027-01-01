#!/usr/bin/env python3
"""Scrape YouTube playlists/searches → review CSV/XLSX (resumable, parallel)."""
from __future__ import annotations

import argparse
import json
import re
import subprocess
import sys
import threading
import time
import xml.etree.ElementTree as ET
from concurrent.futures import ThreadPoolExecutor, as_completed
from pathlib import Path
from urllib.parse import quote_plus

# Unbuffered UTF-8 progress when piped / backgrounded (e.g., pythonw.exe Task Scheduler)
for _stream in (sys.stdout, sys.stderr):
    if _stream is not None and hasattr(_stream, "reconfigure"):
        try:
            _stream.reconfigure(encoding="utf-8", errors="replace", line_buffering=True)
        except Exception:
            pass

import pandas as pd
import requests

from classify import classify_mod_type, classify_permission, summarize_description
from links import extract_download_links, primary_link
from paths_util import (
    CHECKS,
    COMMENTS,
    DEFAULT_PLAYLISTS,
    DEFAULT_RECENT_SEARCHES,
    DEFAULT_SEARCHES,
    KNOWN_CHANNELS,
    LIVE,
    OVERRIDES,
    PUBLISH,
    REVIEW_CSV,
    REVIEW_XLSX,
    STATE,
    VIDEOS,
    WORK,
    ensure_dirs,
)
from publish_index import is_installable
from verify import check_link

UA = "SSF2ModManager-ArchiveIndex/0.1"
# Packs are multi character/stage zips — still verify hosts and publish when Working.
INSTALLABLE_TYPES = frozenset({"character", "stage", "pack"})
SSF2_TITLE_RE = re.compile(r"(\bssf2\w*\b|smash\s*flash)", re.I)
ATOM_NS = {"atom": "http://www.w3.org/2005/Atom", "yt": "http://www.youtube.com/xml/schemas/2015"}


def is_ssf2_relevant(title: str) -> bool:
    return bool(SSF2_TITLE_RE.search(title or ""))

_thread_local = threading.local()
_io_lock = threading.Lock()


def load_json(path: Path, default):
    if path.exists():
        return json.loads(path.read_text(encoding="utf-8-sig"))
    return default


def save_json(path: Path, data) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(data, indent=2, ensure_ascii=False), encoding="utf-8")


def _thread_session() -> requests.Session:
    s = getattr(_thread_local, "session", None)
    if s is None:
        s = requests.Session()
        s.headers.update({"User-Agent": UA})
        _thread_local.session = s
    return s


def _thread_ydl():
    """One YoutubeDL per worker thread (API is not cross-thread safe)."""
    ydl = getattr(_thread_local, "ydl", None)
    if ydl is None:
        from yt_dlp import YoutubeDL

        ydl = YoutubeDL(
            {
                "quiet": True,
                "no_warnings": True,
                "skip_download": True,
                "ignoreerrors": True,
            }
        )
        _thread_local.ydl = ydl
    return ydl


def yt_dlp_flat(url: str, *, playlist_end: int = 0) -> list[dict]:
    cmd = [
        sys.executable,
        "-m",
        "yt_dlp",
        "--flat-playlist",
        "--dump-single-json",
        "--no-warnings",
    ]
    if playlist_end > 0:
        cmd.extend(["--playlist-end", str(playlist_end)])
    cmd.append(url)
    proc = subprocess.run(cmd, capture_output=True, text=True, encoding="utf-8", errors="replace")
    if proc.returncode != 0:
        print(f"[warn] yt-dlp failed for {url}: {proc.stderr[:400]}", file=sys.stderr)
        return []
    try:
        data = json.loads(proc.stdout)
    except json.JSONDecodeError:
        return []
    entries = data.get("entries") or []
    out = []
    for e in entries:
        if not e:
            continue
        vid = e.get("id")
        if not vid:
            continue
        out.append(
            {
                "id": vid,
                "title": e.get("title") or "",
                "url": e.get("url") or f"https://www.youtube.com/watch?v={vid}",
                "uploader": e.get("uploader") or e.get("channel") or "",
            }
        )
    return out


def yt_dlp_video(video_id: str) -> dict | None:
    cache_path = VIDEOS / f"{video_id}.json"
    if cache_path.exists():
        return json.loads(cache_path.read_text(encoding="utf-8"))
    url = f"https://www.youtube.com/watch?v={video_id}"
    try:
        data = _thread_ydl().extract_info(url, download=False)
    except Exception as err:
        print(f"[warn] metadata fail {video_id}: {err}", file=sys.stderr)
        return None
    if not data:
        print(f"[warn] metadata fail {video_id}: empty", file=sys.stderr)
        return None
    save_json(cache_path, data)
    return data


def yt_dlp_comments(video_id: str) -> list[dict]:
    """Top comments (cached). Used when the description has no download host."""
    cache_path = COMMENTS / f"{video_id}.json"
    if cache_path.exists():
        try:
            data = json.loads(cache_path.read_text(encoding="utf-8"))
            if isinstance(data, list):
                return data
        except Exception:
            pass
    url = f"https://www.youtube.com/watch?v={video_id}"
    try:
        from yt_dlp import YoutubeDL

        # Do not pass max_comments=[n,0,0] — the zero reply slots make yt-dlp return no comments.
        ydl = YoutubeDL(
            {
                "quiet": True,
                "no_warnings": True,
                "skip_download": True,
                "getcomments": True,
            }
        )
        info = ydl.extract_info(url, download=False) or {}
        comments = info.get("comments") or []
    except Exception as err:
        print(f"[warn] comments fail {video_id}: {err}", file=sys.stderr)
        comments = []
    save_json(cache_path, comments)
    return comments


def links_from_comments(comments: list[dict], *, uploader: str = "", channel_id: str = "") -> list[dict]:
    """Prefer the uploader's comments (pinned download posts), then everyone else."""
    uploader_l = (uploader or "").strip().lower()
    channel = (channel_id or "").strip()
    uploader_blobs: list[str] = []
    other_blobs: list[str] = []
    for c in comments or []:
        if not isinstance(c, dict):
            continue
        text = str(c.get("text") or "")
        if not text.strip():
            continue
        author = str(c.get("author") or "")
        author_id = str(c.get("author_id") or c.get("author_url") or "")
        is_uploader = False
        if channel and channel in author_id:
            is_uploader = True
        elif uploader_l and uploader_l in author.lower().replace("@", ""):
            is_uploader = True
        elif uploader_l and author.lower().replace("@", "") in uploader_l:
            is_uploader = True
        (uploader_blobs if is_uploader else other_blobs).append(text)

    found: list[dict] = []
    seen: set[str] = set()
    for blob in uploader_blobs + other_blobs:
        for link in extract_download_links(blob):
            key = link["url"].lower()
            if key in seen:
                continue
            seen.add(key)
            found.append(link)
        if found and uploader_blobs:
            # Once we have hosts from the uploader, stop scanning others.
            break
    return found


def merge_links(primary: list[dict], extra: list[dict]) -> list[dict]:
    seen = {L["url"].lower() for L in primary}
    out = list(primary)
    for link in extra:
        key = link["url"].lower()
        if key in seen:
            continue
        seen.add(key)
        out.append(link)
    return out


def apply_overrides(row: dict, overrides: dict) -> dict:
    o = overrides.get(row["id"]) or {}
    for k, v in o.items():
        if v is not None and v != "":
            row[k] = v
    return row


def process_video(video_id: str, title_hint: str, overrides: dict) -> dict | None:
    session = _thread_session()
    meta = yt_dlp_video(video_id)
    if not meta:
        return None
    title = meta.get("title") or title_hint or ""
    desc = meta.get("description") or ""
    creator = meta.get("uploader") or meta.get("channel") or ""
    upload = meta.get("upload_date") or ""
    if upload and len(upload) == 8:
        upload = f"{upload[0:4]}-{upload[4:6]}-{upload[6:8]}"
    youtube_url = meta.get("webpage_url") or f"https://www.youtube.com/watch?v={video_id}"

    mod_type = classify_mod_type(title, desc)
    permission = classify_permission(desc)
    summary = summarize_description(title, desc)
    links = extract_download_links(desc)
    # Creators often put MediaFire/Drive only in a comment (uploader / pinned).
    # Always merge comments for character/stage/pack — desc may only have Steam/dead hosts.
    if mod_type in INSTALLABLE_TYPES:
        comments = yt_dlp_comments(video_id)
        channel_id = str(meta.get("channel_id") or meta.get("uploader_id") or "")
        comment_links = links_from_comments(comments, uploader=creator, channel_id=channel_id)
        if comment_links:
            before = {L["url"].lower() for L in links}
            links = merge_links(links, comment_links)
            if any(L["url"].lower() not in before for L in comment_links):
                if "[download link from comments]" not in summary:
                    summary = (summary + " [download link from comments]").strip()

    checked = []
    # Verify real hosts for character / stage / pack; leave other types unchecked.
    if mod_type in INSTALLABLE_TYPES:
        for link in links:
            ck = CHECKS / f"{video_id}_{abs(hash(link['url'])) % 10_000_000}.json"
            result = None
            if ck.exists():
                try:
                    result = json.loads(ck.read_text(encoding="utf-8"))
                except Exception:
                    result = None
            # Never trust a prior Dead/Error — MediaFire/Drive checks flake and URLs get cleaned.
            if result is None or str(result.get("status") or "").lower() in ("dead", "error"):
                result = check_link(link["url"], link["host"], session)
                save_json(ck, result)
            checked.append(result)
    else:
        checked = [{"url": l["url"], "host": l["host"], "status": "Unchecked", "resolved": None} for l in links]

    working = [c for c in checked if c.get("status") == "Working"]
    primary = primary_link(
        [{"url": c["url"], "host": c["host"]} for c in working]
    ) or primary_link(links)
    primary_status = "Dead"
    primary_url = ""
    if primary:
        primary_url = primary["url"]
        match = next((c for c in checked if c["url"] == primary_url), None)
        if match:
            primary_status = match.get("status") or "Error"
        elif working:
            primary_url = working[0]["url"]
            primary_status = "Working"

    if any(c.get("status") == "Working" for c in checked):
        link_status = "Working"
        if not primary_url and working:
            primary_url = working[0]["url"]
            primary_status = "Working"
    elif checked and all(c.get("status") == "Unchecked" for c in checked):
        link_status = "Unchecked"
    elif checked:
        link_status = checked[0].get("status") or "Error"
    else:
        link_status = "Dead"

    row = {
        "id": video_id,
        "title": title,
        "youtubeUrl": youtube_url,
        "creator": creator,
        "uploadDate": upload,
        "modType": mod_type,
        "descriptionSummary": summary,
        "downloadLink": primary_url,
        "linkStatus": link_status if primary_status == "Working" or not working else primary_status,
        "allLinks": json.dumps(
            [{"url": c["url"], "host": c["host"], "status": c["status"]} for c in checked],
            ensure_ascii=False,
        ),
        "permission": permission,
        # No automatic GameBanana match — fuzzy search false-flagged installable rows.
        "onGameBanana": "",
        "gameBananaUrl": "",
        "notes": "",
        "host": (primary or {}).get("host") or "",
    }
    if working:
        row["linkStatus"] = "Working"
        row["downloadLink"] = working[0]["url"]
        row["host"] = working[0]["host"]
    return apply_overrides(row, overrides)


def collect_playlist_ids(playlists: list[str]) -> dict[str, str]:
    """id -> title hint from curated playlists only."""
    found: dict[str, str] = {}
    for pl in playlists:
        print(f"[scan] playlist {pl}")
        for e in yt_dlp_flat(pl):
            found[e["id"]] = e.get("title") or ""
        time.sleep(0.15)
    return found


def collect_search_ids(searches: list[str], search_limit: int, already: set[str]) -> dict[str, str]:
    """id -> title hint from general searches; skips ids already known."""
    found: dict[str, str] = {}
    for q in searches:
        url = f"ytsearch{search_limit}:{q}"
        print(f"[scan] search {q}")
        for e in yt_dlp_flat(url):
            vid = e["id"]
            if vid in already or vid in found:
                continue
            found[vid] = e.get("title") or ""
        time.sleep(0.2)
    return found


def collect_recent_search_ids(
    searches: list[str],
    recent_limit: int,
    already: set[str],
) -> dict[str, str]:
    """Upload-date sorted YouTube searches (sp=CAI%253D) pre-filtered for SSF2 titles."""
    found: dict[str, str] = {}
    if recent_limit <= 0:
        return found
    for q in searches:
        url = f"https://www.youtube.com/results?search_query={quote_plus(q)}&sp=CAI%253D"
        print(f"[scan] recent {q} (limit={recent_limit})")
        kept = 0
        for e in yt_dlp_flat(url, playlist_end=recent_limit):
            vid = e["id"]
            title = e.get("title") or ""
            if vid in already or vid in found:
                continue
            if not is_ssf2_relevant(title):
                continue
            found[vid] = title
            kept += 1
        print(f"[scan] recent {q}: +{kept} new SSF2 candidate(s)")
        time.sleep(0.2)
    return found


def _load_published_ids() -> set[str]:
    wt_pub = WORK / "main-worktree" / "src" / "ArchiveMods" / "archive-mods-index.json"
    src = wt_pub if wt_pub.exists() else PUBLISH
    if not src.exists():
        return set()
    try:
        doc = json.loads(src.read_text(encoding="utf-8-sig"))
        return {
            str(e.get("id") or e.get("youtubeId") or "").strip()
            for e in (doc.get("entries") or [])
            if e and (e.get("id") or e.get("youtubeId"))
        }
    except Exception:
        return set()


def load_or_build_known_channels() -> dict[str, dict]:
    """Load cached SSF2 creator channel_id map, building once from cache/videos/*.json."""
    if KNOWN_CHANNELS.exists():
        try:
            data = json.loads(KNOWN_CHANNELS.read_text(encoding="utf-8-sig"))
            if isinstance(data, dict) and data:
                return data
        except Exception:
            pass

    pub_ids = _load_published_ids()
    channels: dict[str, dict] = {}
    print("[scan] building known_channels.json from cached video metadata...")
    for path in VIDEOS.glob("*.json"):
        try:
            d = json.loads(path.read_text(encoding="utf-8", errors="ignore"))
        except Exception:
            continue
        cid = str(d.get("channel_id") or "").strip()
        if not cid:
            continue
        vid = path.stem
        upload_date = str(d.get("upload_date") or "")
        title = str(d.get("title") or "")
        in_pub = vid in pub_ids
        is_recent_ssf2 = upload_date >= "20250101" and is_ssf2_relevant(title)
        if not in_pub and not is_recent_ssf2:
            continue
        rec = channels.get(cid)
        name = str(d.get("channel") or d.get("uploader") or "").strip()
        if rec is None:
            rec = {"name": name, "last_upload": upload_date, "pub_count": 0}
            channels[cid] = rec
        if name and not rec.get("name"):
            rec["name"] = name
        if upload_date and upload_date > str(rec.get("last_upload") or ""):
            rec["last_upload"] = upload_date
        if in_pub:
            rec["pub_count"] = int(rec.get("pub_count") or 0) + 1

    save_json(KNOWN_CHANNELS, channels)
    print(f"[scan] built known_channels.json with {len(channels)} SSF2 creator channels")
    return channels


def register_known_channel(channels: dict[str, dict], video_id: str, passed: bool) -> None:
    """Incrementally register a video's channel_id into known_channels.json."""
    cache_path = VIDEOS / f"{video_id}.json"
    if not cache_path.exists():
        return
    try:
        d = json.loads(cache_path.read_text(encoding="utf-8", errors="ignore"))
    except Exception:
        return
    cid = str(d.get("channel_id") or "").strip()
    if not cid:
        return
    upload_date = str(d.get("upload_date") or "")
    name = str(d.get("channel") or d.get("uploader") or "").strip()
    rec = channels.get(cid)
    changed = False
    if rec is None:
        channels[cid] = {"name": name, "last_upload": upload_date, "pub_count": 1 if passed else 0}
        changed = True
    else:
        if name and not rec.get("name"):
            rec["name"] = name
            changed = True
        if upload_date and upload_date > str(rec.get("last_upload") or ""):
            rec["last_upload"] = upload_date
            changed = True
        if passed:
            rec["pub_count"] = int(rec.get("pub_count") or 0) + 1
            changed = True
    if changed:
        save_json(KNOWN_CHANNELS, channels)


def _fetch_channel_rss(cid: str) -> tuple[str, list[tuple[str, str, str]]]:
    """Fetch a YouTube channel's Atom RSS feed -> list of (video_id, title, published)."""
    url = f"https://www.youtube.com/feeds/videos.xml?channel_id={cid}"
    session = _thread_session()
    try:
        resp = session.get(url, timeout=10)
        if resp.status_code != 200 or not resp.text:
            return cid, []
        root = ET.fromstring(resp.text)
    except Exception:
        return cid, []

    items: list[tuple[str, str, str]] = []
    for entry in root.findall("atom:entry", ATOM_NS):
        vid_el = entry.find("yt:videoId", ATOM_NS)
        title_el = entry.find("atom:title", ATOM_NS)
        pub_el = entry.find("atom:published", ATOM_NS)
        vid = (vid_el.text or "").strip() if vid_el is not None else ""
        title = (title_el.text or "").strip() if title_el is not None else ""
        pub = (pub_el.text or "").strip() if pub_el is not None else ""
        if vid:
            items.append((vid, title, pub))
    return cid, items


def collect_creator_rss_ids(
    channels: dict[str, dict],
    already: set[str],
    *,
    workers: int = 12,
    backfill_year: int = 0,
    backfill_limit: int = 150,
) -> dict[str, str]:
    """Poll known SSF2 creators' Atom RSS feeds and pre-filter by SSF2 title relevance."""
    found: dict[str, str] = {}
    if not channels:
        return found

    cids = sorted(channels.keys())
    print(f"[scan] rss polling {len(cids)} known SSF2 creator channel(s) (workers={workers})")
    overflow_cids: list[str] = []
    cutoff_iso = f"{backfill_year}-01-01" if backfill_year > 0 else ""

    with ThreadPoolExecutor(max_workers=max(1, workers)) as pool:
        futures = {pool.submit(_fetch_channel_rss, cid): cid for cid in cids}
        for fut in as_completed(futures):
            cid, items = fut.result()
            if not items:
                continue
            had_ssf2_in_rss = False
            oldest_pub = ""
            for vid, title, pub in items:
                if pub and (not oldest_pub or pub < oldest_pub):
                    oldest_pub = pub
                if not is_ssf2_relevant(title):
                    continue
                had_ssf2_in_rss = True
                if vid in already or vid in found:
                    continue
                found[vid] = title

            # If backfilling a target year and RSS's 15-item cap did not reach Jan 1 of that year,
            # queue this active creator for a deeper /videos flat scan.
            if backfill_year > 0 and len(items) >= 14 and oldest_pub >= cutoff_iso:
                rec = channels.get(cid) or {}
                if had_ssf2_in_rss or int(rec.get("pub_count") or 0) >= 3 or str(rec.get("last_upload") or "") >= f"{backfill_year}0101":
                    overflow_cids.append(cid)

    print(f"[scan] rss complete: +{len(found)} new SSF2 candidate(s)")

    if overflow_cids and backfill_limit > 0:
        print(
            f"[scan] channel-backfill ({backfill_year}): scanning /videos for "
            f"{len(overflow_cids)} high-volume creator(s) (limit={backfill_limit})"
        )
        added_bf = 0
        for cid in sorted(overflow_cids):
            name = (channels.get(cid) or {}).get("name") or cid
            url = f"https://www.youtube.com/channel/{cid}/videos"
            entries = yt_dlp_flat(url, playlist_end=backfill_limit)
            ch_new = 0
            for e in entries:
                vid = e["id"]
                title = e.get("title") or ""
                if vid in already or vid in found:
                    continue
                if not is_ssf2_relevant(title):
                    continue
                found[vid] = title
                ch_new += 1
                added_bf += 1
            if ch_new:
                print(f"[scan] channel-backfill {name} ({cid}): +{ch_new} new SSF2 candidate(s)")
            time.sleep(0.15)
        print(f"[scan] channel-backfill complete: +{added_bf} additional candidate(s)")

    return found


def write_tables(rows: list[dict]) -> None:
    if not rows:
        print("[warn] no rows to write")
        return
    df = pd.DataFrame(rows)
    # Hyperlink-friendly Video column for Excel (rows reloaded from CSV already have Video)
    df_out = df.copy()
    if "Video" in df_out.columns:
        df_out = df_out.drop(columns=["Video"])
    df_out.insert(
        0,
        "Video",
        df_out.apply(
            lambda r: f'=HYPERLINK("{r["youtubeUrl"]}","{str(r["title"]).replace(chr(34), chr(39))}")',
            axis=1,
        ),
    )
    cols = [
        "Video",
        "creator",
        "uploadDate",
        "modType",
        "descriptionSummary",
        "downloadLink",
        "linkStatus",
        "permission",
        "onGameBanana",
        "gameBananaUrl",
        "notes",
        "id",
        "youtubeUrl",
        "title",
        "host",
        "allLinks",
    ]
    for c in cols:
        if c not in df_out.columns:
            df_out[c] = ""
    df_out = df_out[cols]
    df_out.to_csv(REVIEW_CSV, index=False, encoding="utf-8-sig")
    df_out.to_excel(REVIEW_XLSX, index=False)
    print(f"[ok] wrote {REVIEW_CSV} ({len(rows)} rows)")
    print(f"[ok] wrote {REVIEW_XLSX}")


def fetch_batch(
    label: str,
    ids: dict[str, str],
    *,
    rows_by_id: dict[str, dict],
    done: set[str],
    state: dict,
    overrides: dict,
    workers: int,
    limit_remaining: int | None,
    known_channels: dict[str, dict] | None = None,
) -> int:
    """Fetch/classify a batch of video ids. Returns how many new rows were attempted."""
    ordered = list(ids.items())
    if limit_remaining is not None:
        if limit_remaining <= 0:
            print(f"[scan] {label}: skipped (--limit reached)")
            return 0
        ordered = ordered[:limit_remaining]

    pending: list[tuple[int, str, str]] = []
    for i, (vid, hint) in enumerate(ordered, 1):
        if vid in done and vid in rows_by_id:
            print(f"[{label} {i}/{len(ordered)}] skip cached {vid}")
            continue
        pending.append((i, vid, hint))

    print(f"[scan] {label}: unique={len(ordered)} to_fetch={len(pending)} workers={workers}")
    save_json(
        LIVE,
        {
            "phase": label,
            "status": "running" if pending else "idle",
            "index": 0,
            "total": len(pending),
            "current_id": "",
            "current_title": "",
            "current_pass": False,
            "updated": time.strftime("%Y-%m-%dT%H:%M:%SZ", time.gmtime()),
        },
    )
    if not pending:
        return 0

    completed = 0

    def _work(item: tuple[int, str, str]):
        i, vid, hint = item
        row = process_video(vid, hint, overrides)
        return i, vid, hint, row

    with ThreadPoolExecutor(max_workers=workers) as pool:
        futures = {pool.submit(_work, item): item for item in pending}
        for fut in as_completed(futures):
            i, vid, hint, row = fut.result()
            completed += 1
            title = (hint or (row or {}).get("title") or "")[:60]
            passed = bool(row and is_installable(row))
            if row:
                with _io_lock:
                    rows_by_id[vid] = row
                    done.add(vid)
                    state["done"] = sorted(done)
                    save_json(STATE, state)
                    save_json(
                        LIVE,
                        {
                            "phase": label,
                            "status": "running",
                            "index": completed,
                            "total": len(pending),
                            "batch_index": i,
                            "batch_total": len(ordered),
                            "current_id": vid,
                            "current_title": row.get("title") or title,
                            "current_pass": passed,
                            "current_type": row.get("modType") or "",
                            "current_link": row.get("linkStatus") or "",
                            "updated": time.strftime("%Y-%m-%dT%H:%M:%SZ", time.gmtime()),
                        },
                    )
                    if completed % 10 == 0:
                        write_tables(list(rows_by_id.values()))
                    if known_channels is not None and (passed or (is_ssf2_relevant(row.get("title") or "") and row.get("modType") in INSTALLABLE_TYPES)):
                        register_known_channel(known_channels, vid, passed)
                print(
                    f"[{label} {i}/{len(ordered)}] ok {vid} {title} "
                    f"type={row.get('modType')} link={row.get('linkStatus')}"
                )
            else:
                with _io_lock:
                    save_json(
                        LIVE,
                        {
                            "phase": label,
                            "status": "running",
                            "index": completed,
                            "total": len(pending),
                            "batch_index": i,
                            "batch_total": len(ordered),
                            "current_id": vid,
                            "current_title": title,
                            "current_pass": False,
                            "updated": time.strftime("%Y-%m-%dT%H:%M:%SZ", time.gmtime()),
                        },
                    )
                print(f"[{label} {i}/{len(ordered)}] fail {vid} {title}")

    write_tables(list(rows_by_id.values()))
    save_json(
        LIVE,
        {
            "phase": label,
            "status": "done",
            "index": completed,
            "total": len(pending),
            "current_id": "",
            "current_title": "",
            "current_pass": False,
            "updated": time.strftime("%Y-%m-%dT%H:%M:%SZ", time.gmtime()),
        },
    )
    return len(pending)


def main() -> int:
    ap = argparse.ArgumentParser(description="Build SSF2 YouTube mods review table")
    ap.add_argument("--playlists", nargs="*", default=None, help="Playlist URLs (default: built-in two)")
    ap.add_argument("--no-search", action="store_true", help="Skip YouTube search queries")
    ap.add_argument("--search-limit", type=int, default=40, help="Results per relevance search query (default 40)")
    ap.add_argument("--recent-limit", type=int, default=40, help="Results per upload-date sorted query (default 40; 0=skip)")
    ap.add_argument("--no-rss", action="store_true", help="Skip known-creator Atom RSS polling")
    ap.add_argument("--rss-workers", type=int, default=12, help="Parallel RSS workers (default 12)")
    ap.add_argument("--channel-backfill-year", type=int, default=0, help="Also scan /videos for prolific creators whose RSS doesn't reach Jan 1 of this year (0=off)")
    ap.add_argument("--channel-backfill-limit", type=int, default=150, help="Max /videos entries per overflow creator during backfill (default 150)")
    ap.add_argument("--limit", type=int, default=0, help="Max videos to process (0=all)")
    ap.add_argument("--workers", type=int, default=6, help="Parallel video workers (default 6)")
    args = ap.parse_args()

    ensure_dirs()
    playlists = args.playlists if args.playlists is not None else DEFAULT_PLAYLISTS
    searches = [] if args.no_search else DEFAULT_SEARCHES
    recent_searches = [] if (args.no_search or args.recent_limit <= 0) else DEFAULT_RECENT_SEARCHES
    overrides = load_json(OVERRIDES, {})
    state = load_json(STATE, {"done": []})
    done = set(state.get("done") or [])
    workers = max(1, int(args.workers))
    limit_remaining: int | None = args.limit if args.limit > 0 else None

    rows_by_id: dict[str, dict] = {}
    if REVIEW_CSV.exists():
        try:
            prev = pd.read_csv(REVIEW_CSV)
            for _, r in prev.iterrows():
                rows_by_id[str(r.get("id"))] = r.to_dict()
        except Exception:
            pass

    known_channels = None if args.no_rss else load_or_build_known_channels()

    # 1) Curated playlists first — fetch immediately so progress starts right away.
    playlist_ids = collect_playlist_ids(playlists)
    attempted = fetch_batch(
        "playlist",
        playlist_ids,
        rows_by_id=rows_by_id,
        done=done,
        state=state,
        overrides=overrides,
        workers=workers,
        limit_remaining=limit_remaining,
        known_channels=known_channels,
    )
    if limit_remaining is not None:
        limit_remaining = max(0, limit_remaining - attempted)

    # 2) Upload-date sorted searches — catches brand-new low-view SSF2 mods immediately.
    if recent_searches and (limit_remaining is None or limit_remaining > 0):
        already = set(playlist_ids) | done | set(rows_by_id)
        recent_ids = collect_recent_search_ids(recent_searches, args.recent_limit, already)
        attempted = fetch_batch(
            "recent",
            recent_ids,
            rows_by_id=rows_by_id,
            done=done,
            state=state,
            overrides=overrides,
            workers=workers,
            limit_remaining=limit_remaining,
            known_channels=known_channels,
        )
        if limit_remaining is not None:
            limit_remaining = max(0, limit_remaining - attempted)
    else:
        print("[scan] recent upload-date search phase skipped")

    # 3) Known SSF2 creators' Atom RSS feeds (+ optional high-volume /videos backfill).
    if known_channels is not None and (limit_remaining is None or limit_remaining > 0):
        already = set(playlist_ids) | done | set(rows_by_id)
        rss_ids = collect_creator_rss_ids(
            known_channels,
            already,
            workers=args.rss_workers,
            backfill_year=args.channel_backfill_year,
            backfill_limit=args.channel_backfill_limit,
        )
        attempted = fetch_batch(
            "rss",
            rss_ids,
            rows_by_id=rows_by_id,
            done=done,
            state=state,
            overrides=overrides,
            workers=workers,
            limit_remaining=limit_remaining,
            known_channels=known_channels,
        )
        if limit_remaining is not None:
            limit_remaining = max(0, limit_remaining - attempted)
    else:
        print("[scan] creator rss phase skipped")

    # 4) General relevance searches; skip ids already known.
    if searches and (limit_remaining is None or limit_remaining > 0):
        already = set(playlist_ids) | done | set(rows_by_id)
        search_ids = collect_search_ids(searches, args.search_limit, already)
        fetch_batch(
            "search",
            search_ids,
            rows_by_id=rows_by_id,
            done=done,
            state=state,
            overrides=overrides,
            workers=workers,
            limit_remaining=limit_remaining,
            known_channels=known_channels,
        )
    else:
        print("[scan] search phase skipped")

    write_tables(list(rows_by_id.values()))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
