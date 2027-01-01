#!/usr/bin/env python3
"""Daily unattended YouTube Archive sync: scrape -> publish -> verify -> git push -> Discord embed."""
from __future__ import annotations

import argparse
import json
import os
import shutil
import subprocess
import sys
import time
import urllib.error
import urllib.request
from datetime import datetime, timezone
from pathlib import Path

for _stream in (sys.stdout, sys.stderr):
    if _stream is not None and hasattr(_stream, "reconfigure"):
        try:
            _stream.reconfigure(encoding="utf-8", errors="replace")
        except Exception:
            pass

from paths_util import PUBLISH, ROOT, WORK, ensure_dirs

HERE = Path(__file__).resolve().parent
LOG_PATH = WORK / "auto_sync.log"
MAIN_WORKTREE = WORK / "main-worktree"
INDEX_REL = Path("src") / "ArchiveMods" / "archive-mods-index.json"
WEBHOOK_FILE = Path(os.environ.get("APPDATA", "")) / "SSF2ModManager" / "archive_sync_webhook.txt"
VIDEOS_WEBHOOK_FILE = Path(os.environ.get("APPDATA", "")) / "SSF2ModManager" / "archive_videos_webhook.txt"
POSTED_IDS_FILE = WORK / "discord_posted_ids.json"


def log(msg: str) -> None:
    ts = datetime.now().strftime("%Y-%m-%d %H:%M:%S")
    line = f"[{ts}] {msg}"
    print(line, flush=True)
    try:
        LOG_PATH.parent.mkdir(parents=True, exist_ok=True)
        with LOG_PATH.open("a", encoding="utf-8") as f:
            f.write(line + "\n")
    except Exception:
        pass


def load_entries(path: Path) -> dict[str, dict]:
    if not path.exists():
        return {}
    doc = json.loads(path.read_text(encoding="utf-8"))
    out: dict[str, dict] = {}
    for e in doc.get("entries") or []:
        eid = str(e.get("id") or e.get("youtubeId") or "").strip()
        if eid:
            out[eid] = e
    return out


def _subprocess_env() -> dict[str, str]:
    env = os.environ.copy()
    env["PYTHONUTF8"] = "1"
    env["PYTHONIOENCODING"] = "utf-8"
    return env


def _creation_flags() -> int:
    return int(getattr(subprocess, "CREATE_NO_WINDOW", 0))


def run_step(cmd: list[str], cwd: Path, label: str) -> bool:
    log(f"run {label}: {' '.join(cmd)}")
    proc = subprocess.run(
        cmd,
        cwd=str(cwd),
        capture_output=True,
        text=True,
        encoding="utf-8",
        errors="replace",
        env=_subprocess_env(),
        creationflags=_creation_flags(),
    )
    if proc.stdout:
        for ln in proc.stdout.strip().splitlines()[-15:]:
            log(f"  [{label}] {ln}")
    if proc.returncode != 0:
        err_tail = "\n".join((proc.stderr or "").strip().splitlines()[-15:])
        log(f"FAIL {label} rc={proc.returncode}\n{err_tail}")
        return False
    return True


def read_webhook_url() -> str:
    env_url = os.environ.get("SSF2_ARCHIVE_DISCORD_WEBHOOK", "").strip()
    if env_url:
        return env_url
    if WEBHOOK_FILE.exists():
        return WEBHOOK_FILE.read_text(encoding="utf-8-sig").strip()
    return ""


def post_discord(added: list[dict], updated_count: int, total: int, commit_sha: str) -> None:
    url = read_webhook_url()
    if not url:
        log("Discord webhook not configured; skipping embed.")
        return

    lines: list[str] = []
    if added:
        lines.append(f"**+{len(added)} new mod(s) added to the YouTube Archive:**")
        for e in added[:12]:
            name = str(e.get("name") or e.get("id") or "Unknown").strip()
            if len(name) > 80:
                name = name[:77] + "..."
            mtype = str(e.get("modType") or "mod").capitalize()
            yt = str(e.get("youtubeUrl") or "").strip()
            if yt:
                lines.append(f"• [{name}]({yt}) *({mtype})*")
            else:
                lines.append(f"• {name} *({mtype})*")
        if len(added) > 12:
            lines.append(f"• *…and {len(added) - 12} more*")
    elif updated_count > 0:
        lines.append(f"Updated metadata/links for **{updated_count}** existing YouTube Archive mod(s).")

    lines.append("")
    lines.append("> *Automatically synced inside Download Mods → YouTube Archive — no need to run **`Check for Updates.exe`**.*")
    desc = "\n".join(lines)
    if len(desc) > 4000:
        desc = desc[:3990] + "…"

    embed = {
        "title": f"YouTube Archive Sync (+{len(added)} new · {total} total)",
        "url": f"https://github.com/SSF2-Mods-Official/SSF2ModManager/commit/{commit_sha}" if commit_sha else "https://github.com/SSF2-Mods-Official/SSF2ModManager",
        "description": desc,
        "color": 0x5865F2,
        "fields": [
            {"name": "Total Mods", "value": str(total), "inline": True},
            {"name": "New", "value": f"+{len(added)}", "inline": True},
        ],
        "footer": {"text": "Daily YouTube Archive Sync · SSF2ModManager"},
        "timestamp": datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"),
    }

    payload = json.dumps({"username": "SSF2 Mod Manager Updates", "embeds": [embed]}).encode("utf-8")
    req = urllib.request.Request(
        url,
        data=payload,
        headers={
            "Content-Type": "application/json",
            "User-Agent": "SSF2ModManager-ArchiveSync/1.0",
        },
        method="POST",
    )
    try:
        with urllib.request.urlopen(req, timeout=20) as resp:
            log(f"Discord embed posted (HTTP {resp.status}).")
    except Exception as ex:
        log(f"Discord embed failed: {ex}")


def read_videos_webhook_url() -> str:
    env_url = os.environ.get("SSF2_ARCHIVE_VIDEOS_WEBHOOK", "").strip()
    if env_url:
        return env_url
    if VIDEOS_WEBHOOK_FILE.exists():
        return VIDEOS_WEBHOOK_FILE.read_text(encoding="utf-8-sig").strip()
    return ""


def load_posted_ids() -> set[str]:
    if not POSTED_IDS_FILE.exists():
        return set()
    try:
        data = json.loads(POSTED_IDS_FILE.read_text(encoding="utf-8-sig"))
        if isinstance(data, list):
            return {str(x) for x in data if x}
    except Exception:
        pass
    return set()


def save_posted_ids(ids: set[str]) -> None:
    POSTED_IDS_FILE.parent.mkdir(parents=True, exist_ok=True)
    POSTED_IDS_FILE.write_text(json.dumps(sorted(ids), indent=2) + "\n", encoding="utf-8")


def post_video_messages(entries: list[dict], max_posts: int = 25, min_year: int = 0) -> int:
    url = read_videos_webhook_url()
    if not url or not entries:
        return 0

    posted_ids = load_posted_ids()
    to_post = []
    skipped_old = 0
    for e in entries:
        eid = str(e.get("id") or e.get("youtubeId") or "").strip()
        if not eid or eid in posted_ids:
            continue
        if min_year > 0:
            up = str(e.get("uploaded") or "").strip()
            yr = int(up[:4]) if len(up) >= 4 and up[:4].isdigit() else 0
            if yr > 0 and yr < min_year:
                posted_ids.add(eid)
                skipped_old += 1
                continue
        to_post.append((eid, e))

    if skipped_old > 0:
        save_posted_ids(posted_ids)
        log(f"Marked {skipped_old} pre-{min_year} backfill entry/entries as seen without flooding Discord videos channel.")

    if not to_post:
        return 0

    sent = 0
    batch = to_post if max_posts <= 0 else to_post[:max_posts]
    for eid, e in batch:
        title = str(e.get("name") or eid).strip()
        mtype = str(e.get("modType") or "mod").strip().capitalize()
        yt_url = str(e.get("youtubeUrl") or f"https://www.youtube.com/watch?v={eid}").strip()
        dl_url = str(e.get("downloadUrl") or "").strip()

        lines = [
            f"**{title}**",
            f"**Type:** {mtype}",
            f"**Link to video:** {yt_url}",
        ]
        if dl_url:
            lines.append(f"**Link to download:** <{dl_url}>")
        content = "\n".join(lines)

        payload = json.dumps({
            "username": "SSF2 YouTube Archive",
            "content": content,
        }).encode("utf-8")

        for attempt in range(5):
            req = urllib.request.Request(
                url,
                data=payload,
                headers={
                    "Content-Type": "application/json",
                    "User-Agent": "SSF2ModManager-ArchiveSync/1.0",
                },
                method="POST",
            )
            try:
                with urllib.request.urlopen(req, timeout=20) as resp:
                    if resp.status in (200, 204):
                        posted_ids.add(eid)
                        save_posted_ids(posted_ids)
                        sent += 1
                        break
            except urllib.error.HTTPError as he:
                if he.code == 429:
                    retry = 3.0
                    try:
                        body = json.loads(he.read().decode("utf-8", errors="ignore"))
                        if "retry_after" in body:
                            retry = float(body["retry_after"]) + 0.5
                    except Exception:
                        pass
                    hdr_retry = he.headers.get("Retry-After") if he.headers else None
                    if hdr_retry:
                        try:
                            retry = max(retry, float(hdr_retry) + 0.5)
                        except Exception:
                            pass
                    log(f"Rate limited on {eid} (attempt {attempt + 1}/5); sleeping {retry:.1f}s…")
                    time.sleep(retry)
                    continue
                log(f"Video post failed for {eid}: HTTP {he.code}")
                break
            except Exception as ex:
                log(f"Video post failed for {eid}: {ex}")
                break

        time.sleep(1.0)

    log(f"Posted {sent}/{len(batch)} new video message(s) to Discord videos channel.")
    return sent


def restore_index(repo_dir: Path = MAIN_WORKTREE) -> None:
    if not repo_dir.exists():
        return
    subprocess.run(
        ["git", "checkout", "--", "src/ArchiveMods/archive-mods-index.json"],
        cwd=str(repo_dir),
        capture_output=True,
        env=_subprocess_env(),
        creationflags=_creation_flags(),
    )


def _is_valid_worktree(path: Path) -> bool:
    if not path.exists() or not (path / ".git").exists():
        return False
    proc = subprocess.run(
        ["git", "rev-parse", "--is-inside-work-tree"],
        cwd=str(path),
        capture_output=True,
        text=True,
        encoding="utf-8",
        errors="replace",
        env=_subprocess_env(),
        creationflags=_creation_flags(),
    )
    return proc.returncode == 0 and (proc.stdout or "").strip().lower() == "true"


def prepare_main_worktree() -> Path | None:
    """Prepare a clean detached worktree at origin/main without touching ROOT's checked-out branch."""
    if not run_step(["git", "fetch", "origin", "main"], ROOT, "git-fetch"):
        return None

    subprocess.run(
        ["git", "worktree", "prune"],
        cwd=str(ROOT),
        capture_output=True,
        env=_subprocess_env(),
        creationflags=_creation_flags(),
    )

    if MAIN_WORKTREE.exists() and not _is_valid_worktree(MAIN_WORKTREE):
        log(f"Removing broken main worktree at {MAIN_WORKTREE}")
        shutil.rmtree(MAIN_WORKTREE, ignore_errors=True)
        subprocess.run(
            ["git", "worktree", "prune"],
            cwd=str(ROOT),
            capture_output=True,
            env=_subprocess_env(),
            creationflags=_creation_flags(),
        )

    if not MAIN_WORKTREE.exists():
        if not run_step(
            ["git", "worktree", "add", "--detach", str(MAIN_WORKTREE), "origin/main"],
            ROOT,
            "git-worktree-add",
        ):
            return None

    if not run_step(
        ["git", "checkout", "--detach", "--force", "origin/main"],
        MAIN_WORKTREE,
        "git-worktree-reset",
    ):
        return None
    if not run_step(["git", "clean", "-fd"], MAIN_WORKTREE, "git-worktree-clean"):
        return None

    return MAIN_WORKTREE


def main() -> int:
    parser = argparse.ArgumentParser(description="Daily unattended YouTube Archive sync")
    parser.add_argument("--no-push", action="store_true", help="Run scrape & publish without committing/pushing")
    parser.add_argument("--search-limit", type=int, default=40, help="Results per YouTube relevance search query")
    parser.add_argument("--recent-limit", type=int, default=40, help="Results per upload-date sorted search query (0=skip)")
    parser.add_argument("--no-rss", action="store_true", help="Skip known-creator Atom RSS polling")
    parser.add_argument("--channel-backfill-year", type=int, default=0, help="Also scan /videos for prolific creators whose RSS doesn't reach Jan 1 of this year")
    parser.add_argument("--channel-backfill-limit", type=int, default=150, help="Max /videos per overflow creator during backfill")
    parser.add_argument("--max-video-posts", type=int, default=25, help="Max new video messages per run (0=unlimited)")
    parser.add_argument("--min-post-year", type=int, default=0, help="Only post video messages uploaded in or after this year; mark older backfill entries as seen (0=all)")
    parser.add_argument("--post-recent", type=int, default=0, help="Post up to N unposted entries from current index without scraping")
    args = parser.parse_args()

    ensure_dirs()
    if args.post_recent > 0:
        wt_index = MAIN_WORKTREE / INDEX_REL
        src_index = wt_index if wt_index.exists() else PUBLISH
        cur_map = load_entries(src_index)
        posted = load_posted_ids()
        unposted = [e for eid, e in cur_map.items() if eid not in posted]
        post_video_messages(unposted, max_posts=args.post_recent)
        return 0
    log("=== YouTube Archive Auto-Sync started ===")

    wt = prepare_main_worktree()
    if wt is None:
        return 1
    target_index = wt / INDEX_REL

    before_map = load_entries(target_index)
    before_count = len(before_map)
    log(f"Existing published entries (origin/main): {before_count}")

    py = sys.executable
    build_cmd = [
        py,
        str(HERE / "build_archive_index.py"),
        "--search-limit",
        str(args.search_limit),
        "--recent-limit",
        str(args.recent_limit),
    ]
    if args.no_rss:
        build_cmd.append("--no-rss")
    if args.channel_backfill_year > 0:
        build_cmd.extend([
            "--channel-backfill-year",
            str(args.channel_backfill_year),
            "--channel-backfill-limit",
            str(args.channel_backfill_limit),
        ])
    if not run_step(build_cmd, HERE, "build_archive_index"):
        return 1

    if not run_step(
        [py, str(HERE / "publish_index.py"), "--output", str(target_index)],
        HERE,
        "publish_index",
    ):
        restore_index(wt)
        return 1

    hist_script = HERE / "publish_historical_merge.py"
    if hist_script.exists():
        if not run_step(
            [py, str(hist_script), "--output", str(target_index)],
            HERE,
            "publish_historical_merge",
        ):
            restore_index(wt)
            return 1

    try:
        after_map = load_entries(target_index)
    except Exception as ex:
        log(f"ABORT: Published JSON invalid ({ex}); restoring previous index.")
        restore_index(wt)
        return 1

    after_count = len(after_map)
    log(f"New published entries: {after_count}")

    # Safety gate: never wipe the archive if YouTube temporarily errors out.
    if before_count > 50 and after_count < int(before_count * 0.95):
        log(f"ABORT: Entry count dropped too far ({before_count} -> {after_count}); restoring previous index.")
        restore_index(wt)
        return 1

    added_ids = [eid for eid in after_map if eid not in before_map]
    added_entries = [after_map[eid] for eid in added_ids]
    removed_ids = [eid for eid in before_map if eid not in after_map]
    updated_count = sum(
        1 for eid in after_map
        if eid in before_map and after_map[eid] != before_map[eid]
    )
    log(f"Diff: +{len(added_entries)} added, ~{updated_count} updated, -{len(removed_ids)} removed")

    if not added_entries and updated_count == 0 and not removed_ids:
        log("No real entry changes (timestamp only); restoring index and exiting cleanly.")
        restore_index(wt)
        return 0

    if args.no_push:
        log("--no-push set; skipping git commit/push and Discord embed.")
        return 0

    commit_msg = f"Sync YouTube Archive index (+{len(added_entries)} new, {after_count} total)"
    if not run_step(["git", "add", "src/ArchiveMods/archive-mods-index.json"], wt, "git-add"):
        restore_index(wt)
        return 1
    if not run_step(["git", "commit", "-m", commit_msg], wt, "git-commit"):
        restore_index(wt)
        return 1
    if not run_step(["git", "push", "origin", "HEAD:refs/heads/main"], wt, "git-push"):
        return 1

    # Best-effort fast-forward of local main ref when main is not checked out in ROOT.
    subprocess.run(
        ["git", "fetch", "origin", "main:main"],
        cwd=str(ROOT),
        capture_output=True,
        env=_subprocess_env(),
        creationflags=_creation_flags(),
    )

    sha_proc = subprocess.run(
        ["git", "rev-parse", "--short", "HEAD"],
        cwd=str(wt),
        capture_output=True,
        text=True,
        encoding="utf-8",
        errors="replace",
        env=_subprocess_env(),
        creationflags=_creation_flags(),
    )
    short_sha = (sha_proc.stdout or "").strip()
    log(f"Pushed {short_sha} cleanly to origin/main.")

    if added_entries or updated_count > 0:
        post_discord(added_entries, updated_count, after_count, short_sha)
    if added_entries:
        post_video_messages(added_entries, max_posts=args.max_video_posts, min_year=args.min_post_year)

    log("=== YouTube Archive Auto-Sync finished ===")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
