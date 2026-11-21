"""Verify download links are reachable (Working / Dead / Error)."""
from __future__ import annotations

import re
import time
from typing import Any

import requests

from links import clean_url, google_drive_file_id, normalize_dropbox

UA = (
    "Mozilla/5.0 (Windows NT 10.0; Win64; x64) "
    "AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36"
)
MF_HREF_RE = re.compile(
    r'aria-label="Download file"[^>]*href="(https://download\d+\.mediafire\.com/[^"]+)"'
    r'|href="(https://download\d+\.mediafire\.com/[^"]+)"[^>]*aria-label="Download file"'
    r'|href="(https://download\d+\.mediafire\.com/[^"]+)"[^>]*id="downloadButton"',
    re.I | re.S,
)
MF_HREF_FALLBACK = re.compile(r'https://download\d+\.mediafire\.com/[^"\s<>]+', re.I)


def _session() -> requests.Session:
    s = requests.Session()
    s.headers.update({"User-Agent": UA})
    return s


def resolve_mediafire(session: requests.Session, url: str) -> tuple[str | None, str]:
    try:
        r = session.get(url, timeout=25, allow_redirects=True)
        if r.status_code >= 400:
            return None, "Dead"
        # Direct CDN redirect
        if re.search(r"download\d+\.mediafire\.com", r.url, re.I):
            return r.url, "Working"
        html = r.text or ""
        if "Enter Password" in html or "password-protected" in html.lower():
            return None, "Error"
        m = MF_HREF_RE.search(html)
        if m:
            href = next(g for g in m.groups() if g)
            return href, "Working"
        m2 = MF_HREF_FALLBACK.search(html)
        if m2:
            return m2.group(0), "Working"
        if "errno=" in r.url or "File Removed" in html or "Invalid or Deleted File" in html:
            return None, "Dead"
        return None, "Dead"
    except requests.RequestException:
        return None, "Error"


def _gdrive_confirm_url(file_id: str, html: str) -> str:
    """Build the usercontent download URL past the virus-scan interstitial."""
    conf = re.search(r'name=["\']confirm["\']\s+value=["\']([^"\']+)["\']', html, re.I)
    if not conf:
        conf = re.search(r"confirm=([0-9A-Za-z_-]+)", html)
    uuid = re.search(r'name=["\']uuid["\']\s+value=["\']([^"\']+)["\']', html, re.I)
    confirm = conf.group(1) if conf else "t"
    out = (
        f"https://drive.usercontent.google.com/download"
        f"?id={file_id}&export=download&confirm={confirm}"
    )
    if uuid:
        out += f"&uuid={uuid.group(1)}"
    return out


def resolve_gdrive(session: requests.Session, url: str) -> tuple[str | None, str]:
    file_id = google_drive_file_id(url)
    if not file_id:
        return None, "Error"
    # Modern large-file flow lands on drive.usercontent.google.com with a virus-scan form.
    bases = [
        f"https://drive.usercontent.google.com/download?id={file_id}&export=download",
        f"https://drive.google.com/uc?export=download&id={file_id}",
    ]
    try:
        for base in bases:
            r = session.get(base, timeout=25, allow_redirects=True, stream=True)
            ctype = (r.headers.get("Content-Type") or "").lower()
            if r.status_code >= 400:
                r.close()
                continue
            if "text/html" not in ctype:
                r.close()
                return base, "Working"
            text = r.text or ""
            r.close()
            if "not found" in text.lower() and "virus scan" not in text.lower():
                return None, "Dead"
            if (
                "Virus scan warning" in text
                or "download-form" in text
                or "confirm=" in text
                or 'name="confirm"' in text
            ):
                url2 = _gdrive_confirm_url(file_id, text)
                r2 = session.get(url2, timeout=25, allow_redirects=True, stream=True)
                ctype2 = (r2.headers.get("Content-Type") or "").lower()
                disp = (r2.headers.get("Content-Disposition") or "").lower()
                ok = r2.status_code < 400 and (
                    "text/html" not in ctype2 or "attachment" in disp
                )
                r2.close()
                if ok:
                    return url2, "Working"
        return None, "Dead"
    except requests.RequestException:
        return None, "Error"


def check_link(url: str, host: str, session: requests.Session | None = None) -> dict[str, Any]:
    s = session or _session()
    time.sleep(0.05)  # light throttle; parallel scrapes rely on workers, not long sleeps
    try:
        if host == "mediafire":
            page = clean_url(url)
            resolved, status = resolve_mediafire(s, page)
            return {"url": page, "host": host, "status": status, "resolved": resolved}
        if host == "gdrive":
            resolved, status = resolve_gdrive(s, url)
            return {"url": url, "host": host, "status": status, "resolved": resolved}
        if host == "dropbox":
            u = normalize_dropbox(url)
            r = s.head(u, timeout=20, allow_redirects=True)
            if r.status_code >= 400:
                r = s.get(u, timeout=20, stream=True)
            ok = r.status_code < 400
            try:
                r.close()
            except Exception:
                pass
            return {
                "url": url,
                "host": host,
                "status": "Working" if ok else "Dead",
                "resolved": u if ok else None,
            }
        if host == "direct":
            r = s.head(url, timeout=20, allow_redirects=True)
            if r.status_code >= 400:
                r = s.get(url, timeout=20, stream=True)
            ok = r.status_code < 400
            try:
                r.close()
            except Exception:
                pass
            return {
                "url": url,
                "host": host,
                "status": "Working" if ok else "Dead",
                "resolved": url if ok else None,
            }
        if host == "mega":
            # Extracted for review only; not verified as installable in v1
            return {"url": url, "host": host, "status": "Error", "resolved": None}
        return {"url": url, "host": host, "status": "Error", "resolved": None}
    except Exception:
        return {"url": url, "host": host, "status": "Error", "resolved": None}
