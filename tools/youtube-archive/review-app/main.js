const { app, BrowserWindow, ipcMain, shell, session } = require("electron");
const fs = require("fs");
const path = require("path");

const RESULTS = path.resolve(__dirname, "../../../work/youtube-archive/historical_search/results.json");
const LOCK = path.resolve(__dirname, "../../../work/youtube-archive/historical_review_electron.lock");

const TYPE_KEYS = ["character", "stage", "pack", "tools", "other", "re-upload"];

// file:// has no HTTP Referer — YouTube embeds then fail with Error 153.
// Must be a normal https origin, not youtube.com itself (that triggers 152).
const YOUTUBE_EMBED_REFERER = "https://github.com/SSF2ModManager/";

let mainWindow = null;

function setupYouTubeReferer() {
  session.defaultSession.webRequest.onBeforeSendHeaders(
    {
      urls: [
        "*://*.youtube.com/*",
        "*://*.youtube-nocookie.com/*",
        "*://www.youtube.com/*",
        "*://www.youtube-nocookie.com/*",
      ],
    },
    (details, callback) => {
      const headers = { ...details.requestHeaders };
      for (const name of Object.keys(headers)) {
        if (name.toLowerCase() === "referer") delete headers[name];
      }
      headers.Referer = YOUTUBE_EMBED_REFERER;
      callback({ requestHeaders: headers });
    }
  );
}

function acquireLock() {
  try {
    fs.mkdirSync(path.dirname(LOCK), { recursive: true });
    if (fs.existsSync(LOCK)) {
      const old = parseInt(String(fs.readFileSync(LOCK, "utf8")).trim(), 10) || 0;
      // stale lock from dead process — overwrite
      if (old && old !== process.pid) {
        try {
          process.kill(old, 0);
          // still alive — focus existing via second-instance
          return false;
        } catch {
          /* dead */
        }
      }
    }
    fs.writeFileSync(LOCK, String(process.pid), "utf8");
  } catch {
    /* ignore */
  }
  return true;
}

function releaseLock() {
  try {
    if (fs.existsSync(LOCK) && String(fs.readFileSync(LOCK, "utf8")).trim() === String(process.pid)) {
      fs.unlinkSync(LOCK);
    }
  } catch {
    /* ignore */
  }
}

function loadDoc() {
  if (!fs.existsSync(RESULTS)) {
    return { byType: {}, counts: {}, seen: [] };
  }
  return JSON.parse(fs.readFileSync(RESULTS, "utf8"));
}

function flatten(doc) {
  const rows = [];
  const by = doc.byType || {};
  for (const mt of TYPE_KEYS) {
    for (const e of by[mt] || []) {
      if (!e || !e.id) continue;
      const row = { ...e, modType: mt === "tools" ? e.modType || "tools" : mt };
      if (["mod pack/tools", "modpack_tools", "tool"].includes(String(row.modType || "").toLowerCase())) {
        row.modType = "tools";
      }
      rows.push(row);
    }
  }
  for (const [mt, list] of Object.entries(by)) {
    if (TYPE_KEYS.includes(mt)) continue;
    for (const e of list || []) {
      if (e?.id) rows.push({ ...e });
    }
  }
  rows.sort((a, b) => String(a.uploadDate || "").localeCompare(String(b.uploadDate || "")));
  return rows;
}

function rebuild(rows) {
  const by = Object.fromEntries(TYPE_KEYS.map((k) => [k, []]));
  for (const r of rows) {
    let mt = String(r.modType || "other").toLowerCase().trim();
    if (["mod pack/tools", "modpack_tools", "tool"].includes(mt)) mt = "tools";
    if (!by[mt]) mt = "other";
    const clean = { ...r, modType: mt };
    delete clean._verdict;
    by[mt].push(clean);
  }
  return by;
}

function createWindow() {
  mainWindow = new BrowserWindow({
    width: 1600,
    height: 960,
    minWidth: 1200,
    minHeight: 720,
    show: false,
    backgroundColor: "#0f1218",
    title: "SSF2 Historical Review",
    webPreferences: {
      preload: path.join(__dirname, "preload.js"),
      contextIsolation: true,
      nodeIntegration: false,
      zoomFactor: 1,
    },
  });
  mainWindow.once("ready-to-show", () => {
    mainWindow.maximize();
    mainWindow.show();
    mainWindow.focus();
  });
  // Force default zoom (undo any prior setZoomFactor / Ctrl+/- persistence)
  const resetZoom = () => {
    try {
      mainWindow.webContents.setZoomFactor(1);
      mainWindow.webContents.setZoomLevel(0);
    } catch {
      /* ignore */
    }
  };
  mainWindow.webContents.on("did-finish-load", resetZoom);
  mainWindow.webContents.on("dom-ready", resetZoom);
  mainWindow.loadFile(path.join(__dirname, "src", "index.html"));
  mainWindow.on("closed", () => {
    mainWindow = null;
  });
}

const gotLock = app.requestSingleInstanceLock();
if (!gotLock) {
  app.quit();
} else {
  app.on("second-instance", () => {
    if (mainWindow) {
      if (mainWindow.isMinimized()) mainWindow.restore();
      mainWindow.focus();
    }
  });

  app.whenReady().then(() => {
    setupYouTubeReferer();
    acquireLock();
    createWindow();
  });

  app.on("window-all-closed", () => {
    releaseLock();
    if (process.platform !== "darwin") app.quit();
  });

  app.on("before-quit", releaseLock);
}

ipcMain.handle("load-results", () => {
  const doc = loadDoc();
  return {
    path: RESULTS,
    rows: flatten(doc),
    counts: doc.counts || {},
    updatedAt: doc.updatedAt || null,
  };
});

ipcMain.handle("save-rows", (_evt, rows) => {
  const doc = loadDoc();
  doc.byType = rebuild(rows);
  doc.counts = Object.fromEntries(TYPE_KEYS.map((k) => [k, (doc.byType[k] || []).length]));
  doc.updatedAt = new Date().toISOString().replace(/\.\d{3}Z$/, "Z");
  const seen = new Set([...(doc.seen || []), ...rows.map((r) => r.id)]);
  doc.seen = [...seen].sort();
  fs.mkdirSync(path.dirname(RESULTS), { recursive: true });
  fs.writeFileSync(RESULTS, JSON.stringify(doc, null, 2) + "\n", "utf8");
  return { ok: true, counts: doc.counts, path: RESULTS };
});

ipcMain.handle("open-external", (_evt, url) => {
  if (url && /^https?:/i.test(url)) shell.openExternal(url);
});
