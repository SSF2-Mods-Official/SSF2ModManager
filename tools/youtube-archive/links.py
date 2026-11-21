"""Extract download host URLs from video descriptions."""
from __future__ import annotations

import re
from urllib.parse import urlparse, parse_qs, unquote

URL_RE = re.compile(r"https?://[^\s<>\"']+", re.I)

HOST_PATTERNS = [
    ("mediafire", re.compile(r"mediafire\.com", re.I)),
    ("gdrive", re.compile(r"(drive\.google\.com|docs\.google\.com)", re.I)),
    ("mega", re.compile(r"mega\.(nz|co\.nz)", re.I)),
    ("dropbox", re.compile(r"dropbox\.com", re.I)),
    ("direct", re.compile(r"\.(zip|rar|7z|ssf|ssfe|swf)(\?|$)", re.I)),
]


def clean_url(url: str) -> str:
    u = url.rstrip(").,];>'\"")
    # MediaFire zip names sometimes include a literal "#"" (Stage Pack #5). Browsers
    # treat that as a fragment and drop the rest — percent-encode path hashes.
    if re.search(r"mediafire\.com", u, re.I) and "#" in u:
        head, _, tail = u.partition("#")
        # e.g. .../Stage+Pack+  +  5.zip/file  →  .../Stage+Pack+%235.zip/file
        if tail and not tail.startswith("http"):
            u = head + "%23" + tail
    # http MediaFire pages often 404/redirect oddly; https resolves cleanly.
    if re.match(r"http://(www\.)?mediafire\.com/", u, re.I):
        u = "https://" + u[len("http://") :]
    return u


def host_for(url: str) -> str:
    for name, pat in HOST_PATTERNS:
        if pat.search(url):
            return name
    return "other"


def extract_download_links(description: str) -> list[dict]:
    seen = set()
    out = []
    for match in URL_RE.finditer(description or ""):
        url = clean_url(match.group(0))
        key = url.lower()
        if key in seen:
            continue
        host = host_for(url)
        if host == "other":
            continue
        seen.add(key)
        out.append({"url": url, "host": host})
    return out


def primary_link(links: list[dict]) -> dict | None:
    """Prefer MediaFire, then Drive, Dropbox, direct; skip Mega for primary publish."""
    order = {"mediafire": 0, "gdrive": 1, "dropbox": 2, "direct": 3, "mega": 9, "other": 10}
    if not links:
        return None
    return sorted(links, key=lambda L: order.get(L.get("host", "other"), 10))[0]


def google_drive_file_id(url: str) -> str | None:
    try:
        p = urlparse(url)
    except Exception:
        return None
    m = re.search(r"/file/d/([^/]+)", p.path or "")
    if m:
        return m.group(1)
    qs = parse_qs(p.query or "")
    if "id" in qs and qs["id"]:
        return qs["id"][0]
    return None


def normalize_dropbox(url: str) -> str:
    if "dropbox.com" not in url.lower():
        return url
    if "dl=0" in url:
        return url.replace("dl=0", "dl=1")
    if "dl=1" in url:
        return url
    sep = "&" if "?" in url else "?"
    return url + sep + "dl=1"
