const TYPE_LABEL = {
  character: "char",
  stage: "stg",
  pack: "pack",
  tools: "tools",
  other: "oth",
  "re-upload": "reup",
};

const TYPE_FULL = {
  character: "character",
  stage: "stage",
  pack: "pack",
  tools: "mod pack/tools",
  other: "other",
  "re-upload": "re-upload",
};

const LINK_ABBR = {
  Working: "OK",
  working: "OK",
  Dead: "dead",
  dead: "dead",
  Unknown: "?",
  unknown: "?",
};

const HOST_ABBR = {
  mediafire: "MF",
  gdrive: "GD",
  mega: "MG",
  dropbox: "DB",
  direct: "DIR",
  other: "OTH",
};

const COL_LABEL = {
  verdict: "Result",
  type: "Type",
  link: "Link",
  host: "Host",
  date: "Uploaded",
  title: "Title",
};

const UI_PREFS_KEY = "ssf2-historical-review-ui";

const state = {
  rows: [],
  byId: new Map(),
  selectedId: null,
  hideEmptyHost: true,
  // null = no filter; Set of allowed cell values (exact match)
  colFilters: {
    verdict: null,
    type: null,
    link: null,
    host: null,
    date: null,
    title: null,
  },
  sortCol: "date",
  sortAsc: true,
  saveTimer: null,
  dirty: false,
  filterCol: null,
  filterDraft: new Map(), // value -> checked
};

function saveUiPrefs() {
  const filters = {};
  for (const [col, set] of Object.entries(state.colFilters)) {
    filters[col] = set == null ? null : [...set];
  }
  try {
    localStorage.setItem(
      UI_PREFS_KEY,
      JSON.stringify({
        colFilters: filters,
        hideEmptyHost: state.hideEmptyHost,
        sortCol: state.sortCol,
        sortAsc: state.sortAsc,
      })
    );
  } catch {
    /* ignore quota */
  }
}

function loadUiPrefs() {
  try {
    const raw = localStorage.getItem(UI_PREFS_KEY);
    if (!raw) return;
    const data = JSON.parse(raw);
    if (data && typeof data.hideEmptyHost === "boolean") {
      state.hideEmptyHost = data.hideEmptyHost;
    }
    if (typeof data.sortCol === "string") state.sortCol = data.sortCol;
    if (typeof data.sortAsc === "boolean") state.sortAsc = data.sortAsc;
    if (data.colFilters && typeof data.colFilters === "object") {
      for (const col of Object.keys(state.colFilters)) {
        const v = data.colFilters[col];
        state.colFilters[col] = Array.isArray(v) ? new Set(v) : null;
      }
    }
  } catch {
    /* ignore bad prefs */
  }
}

function autoVerdict(row) {
  const mt = String(row.modType || "").toLowerCase();
  const st = String(row.linkStatus || "").toLowerCase();
  const url = String(row.downloadLink || "").trim();
  const host = String(row.host || "").toLowerCase();
  if (mt === "tools") {
    return st === "working" && url.startsWith("http") && !["mega", "other", ""].includes(host)
      ? "PASS"
      : "FAIL";
  }
  if (!["character", "stage", "pack"].includes(mt)) return "FAIL";
  if (st !== "working") return "FAIL";
  if (!url.startsWith("http")) return "FAIL";
  if (["mega", "other", ""].includes(host)) return "FAIL";
  if (String(row.permission || "").toLowerCase() === "restrictive") return "FAIL";
  return "PASS";
}

function verdict(row) {
  const m = String(row.manualVerdict || "").toUpperCase();
  if (m === "PASS" || m === "FAIL") return m;
  return autoVerdict(row);
}

function cell(row, col) {
  switch (col) {
    case "verdict":
      return verdict(row);
    case "type":
      return TYPE_LABEL[row.modType] || row.modType || "";
    case "link":
      return row.linkStatus || "(blank)";
    case "host":
      return String(row.host || "").trim() || "(blank)";
    case "date":
      return row.uploadDate || row.upload_date || "(blank)";
    case "title":
      return row.title || row.id || "";
    default:
      return "";
  }
}

function passesFilters(row, skipCol = null) {
  if (state.hideEmptyHost && !String(row.host || "").trim()) return false;
  for (const [col, allowed] of Object.entries(state.colFilters)) {
    if (skipCol && col === skipCol) continue;
    if (!allowed) continue;
    if (!allowed.has(cell(row, col))) return false;
  }
  return true;
}

function filteredRows() {
  let rows = state.rows.filter((r) => passesFilters(r));
  const col = state.sortCol;
  const dir = state.sortAsc ? 1 : -1;
  rows = [...rows].sort((a, b) => String(cell(a, col)).localeCompare(String(cell(b, col))) * dir);
  return rows;
}

function uniqueValues(col) {
  // Cascading: values from rows that pass other column filters
  const base = state.rows.filter((r) => passesFilters(r, col));
  const set = new Set(base.map((r) => cell(r, col)));
  return [...set].sort((a, b) => a.localeCompare(b, undefined, { sensitivity: "base" }));
}

function counts(rows) {
  const c = { character: 0, stage: 0, pack: 0, tools: 0, other: 0, "re-upload": 0 };
  for (const r of rows) {
    const mt = r.modType || "other";
    if (c[mt] != null) c[mt] += 1;
    else c.other += 1;
  }
  return c;
}

function updateStatus(extra = "") {
  const shown = filteredRows();
  const pass = shown.filter((r) => verdict(r) === "PASS").length;
  const c = counts(state.rows);
  const nFilt = Object.values(state.colFilters).filter((f) => f != null).length;
  const el = document.getElementById("statusLine");
  el.textContent =
    `Showing ${shown.length} / ${state.rows.length}  ·  PASS ${pass}  ·  filters=${nFilt}  ·  ` +
    `char=${c.character} stage=${c.stage} pack=${c.pack} tools=${c.tools} other=${c.other} reup=${c["re-upload"]}` +
    (extra ? `  ·  ${extra}` : state.dirty ? "  ·  unsaved…" : "");
}

function refreshHeaderMarks() {
  document.querySelectorAll(".col-filter").forEach((btn) => {
    const col = btn.dataset.col;
    const on = state.colFilters[col] != null;
    btn.classList.toggle("active", on);
    const caret = btn.querySelector(".caret");
    if (caret) caret.textContent = on ? "▼●" : "▼";
  });
}

function renderTable() {
  const tbody = document.getElementById("tbody");
  const rows = filteredRows();
  const frag = document.createDocumentFragment();
  for (const r of rows) {
    const tr = document.createElement("tr");
    tr.dataset.id = r.id;
    if (r.id === state.selectedId) tr.classList.add("selected");
    const v = verdict(r);
    const typeShort = TYPE_LABEL[r.modType] || r.modType || "";
    const typeFull = TYPE_FULL[r.modType] || typeShort;
    const linkRaw = r.linkStatus || "";
    const linkShort = LINK_ABBR[linkRaw] || (linkRaw ? linkRaw.slice(0, 4) : "");
    const dateRaw = r.uploadDate || "";
    // YYYYMMDD → MM-DD-YY
    const dateShort =
      /^\d{8}$/.test(dateRaw)
        ? `${dateRaw.slice(4, 6)}-${dateRaw.slice(6, 8)}-${dateRaw.slice(2, 4)}`
        : dateRaw;
    const hostKey = String(r.host || "").toLowerCase();
    const hostShort = HOST_ABBR[hostKey] || (r.host ? r.host.slice(0, 3).toUpperCase() : "—");
    tr.innerHTML = `
      <td><span class="badge ${v === "PASS" ? "pass" : "fail"}">${v === "PASS" ? "P" : "F"}</span></td>
      <td title="${escapeAttr(typeFull)}">${escapeHtml(typeShort)}</td>
      <td class="mono" title="${escapeAttr(linkRaw)}">${escapeHtml(linkShort)}</td>
      <td class="mono" title="${escapeAttr(r.host || "")}">${escapeHtml(hostShort)}</td>
      <td class="mono date-cell" title="${escapeAttr(dateRaw)}">${escapeHtml(dateShort)}</td>
      <td class="title-cell" title="${escapeAttr(r.title || "")}">${escapeHtml(r.title || r.id)}</td>
    `;
    frag.appendChild(tr);
  }
  tbody.replaceChildren(frag);
  refreshHeaderMarks();
  updateStatus();
}

function escapeHtml(s) {
  return String(s)
    .replaceAll("&", "&amp;")
    .replaceAll("<", "&lt;")
    .replaceAll(">", "&gt;")
    .replaceAll('"', "&quot;");
}

function escapeAttr(s) {
  return escapeHtml(s).replaceAll("`", "&#96;");
}

function selectRow(id) {
  state.selectedId = id;
  const row = state.byId.get(id);
  document.querySelectorAll("#tbody tr").forEach((tr) => {
    tr.classList.toggle("selected", tr.dataset.id === id);
  });
  if (!row) return;

  document.getElementById("detailTitle").textContent = row.title || row.id;
  const v = verdict(row);
  const manual = ["PASS", "FAIL"].includes(String(row.manualVerdict || "").toUpperCase());
  document.getElementById("detailMeta").textContent =
    `${v}${manual ? " (manual)" : ` (auto=${autoVerdict(row)})`}  ·  ${TYPE_LABEL[row.modType] || row.modType}\n` +
    `${row.linkStatus || "?"}  ·  ${row.host || "—"}  ·  ${row.uploadDate || "?"}\n` +
    `by ${row.creator || "?"}  ·  ${row.downloadLink || "no link"}`;
  document.getElementById("detailDesc").textContent = row.descriptionSummary || "";

  document.getElementById("typeSelect").value = row.modType || "other";
  document.getElementById("resultSelect").value = v;

  const player = document.getElementById("player");
  const empty = document.getElementById("thumbEmpty");
  empty.hidden = true;
  player.hidden = false;
  const next = `https://www.youtube-nocookie.com/embed/${encodeURIComponent(row.id)}?rel=0&modestbranding=1&playsinline=1`;
  if (player.dataset.vid !== row.id) {
    player.dataset.vid = row.id;
    player.src = next;
  }
}

function scheduleSave() {
  state.dirty = true;
  updateStatus();
  clearTimeout(state.saveTimer);
  state.saveTimer = setTimeout(() => saveNow(), 450);
}

async function saveNow() {
  clearTimeout(state.saveTimer);
  await window.reviewApi.saveRows(state.rows);
  state.dirty = false;
  const el = document.getElementById("statusLine");
  el.classList.remove("saved-flash");
  void el.offsetWidth;
  el.classList.add("saved-flash");
  updateStatus("saved");
}

function mutateSelected(fn) {
  const row = state.byId.get(state.selectedId);
  if (!row) return;
  fn(row);
  renderTable();
  selectRow(row.id);
  scheduleSave();
}

/* —— Excel-style filter popover (same idea as the Python GUI) —— */

function openFilter(col, anchorEl) {
  state.filterCol = col;
  const uniques = uniqueValues(col);
  const current = state.colFilters[col];
  state.filterDraft = new Map(uniques.map((v) => [v, current == null || current.has(v)]));

  const pop = document.getElementById("filterPop");
  const backdrop = document.getElementById("filterBackdrop");
  document.getElementById("filterPopTitle").textContent = `Filter — ${COL_LABEL[col] || col}`;
  document.getElementById("filterSearch").value = "";
  rebuildFilterChecks();

  pop.classList.add("is-open");
  backdrop.classList.add("is-open");
  pop.setAttribute("aria-hidden", "false");
  backdrop.setAttribute("aria-hidden", "false");

  const rect = anchorEl.getBoundingClientRect();
  const popW = 320;
  const popH = Math.min(460, window.innerHeight - 24);
  let left = rect.left;
  let top = rect.bottom + 6;
  if (left + popW > window.innerWidth - 12) left = window.innerWidth - popW - 12;
  if (top + popH > window.innerHeight - 12) top = Math.max(12, rect.top - popH - 6);
  pop.style.left = `${Math.max(8, left)}px`;
  pop.style.top = `${top}px`;
  pop.style.maxHeight = `${popH}px`;

  document.getElementById("filterSearch").focus();
}

function rebuildFilterChecks() {
  const q = (document.getElementById("filterSearch").value || "").trim().toLowerCase();
  const list = document.getElementById("filterCheckList");
  const frag = document.createDocumentFragment();
  let shown = 0;
  for (const [val, on] of state.filterDraft.entries()) {
    if (q && !val.toLowerCase().includes(q)) continue;
    shown += 1;
    if (shown > 500) {
      const more = document.createElement("div");
      more.className = "filter-more";
      more.textContent = "…narrow search for more";
      frag.appendChild(more);
      break;
    }
    const label = document.createElement("label");
    label.className = "filter-check";
    const cb = document.createElement("input");
    cb.type = "checkbox";
    cb.checked = on;
    cb.addEventListener("change", () => {
      state.filterDraft.set(val, cb.checked);
    });
    const span = document.createElement("span");
    span.textContent = val.length > 80 ? val.slice(0, 77) + "…" : val;
    span.title = val;
    label.append(cb, span);
    frag.appendChild(label);
  }
  list.replaceChildren(frag);
}

function closeFilter() {
  const pop = document.getElementById("filterPop");
  const backdrop = document.getElementById("filterBackdrop");
  pop.classList.remove("is-open");
  backdrop.classList.remove("is-open");
  pop.setAttribute("aria-hidden", "true");
  backdrop.setAttribute("aria-hidden", "true");
  state.filterCol = null;
}

function filterIsOpen() {
  return document.getElementById("filterPop").classList.contains("is-open");
}

function applyFilterOk() {
  const col = state.filterCol;
  if (!col) return;
  const q = (document.getElementById("filterSearch").value || "").trim().toLowerCase();
  const chosen = new Set();
  for (const [val, on] of state.filterDraft.entries()) {
    if (on) chosen.add(val);
  }
  // Keep previously selected values hidden by search
  if (q && state.colFilters[col]) {
    for (const v of state.colFilters[col]) {
      if (!v.toLowerCase().includes(q)) chosen.add(v);
    }
  }
  if (!chosen.size) {
    alert("Select at least one value.");
    return;
  }
  const all = uniqueValues(col);
  if (chosen.size === all.length && all.every((v) => chosen.has(v))) {
    state.colFilters[col] = null;
  } else {
    state.colFilters[col] = chosen;
  }
  closeFilter();
  saveUiPrefs();
  renderTable();
}

function clearColFilter() {
  const col = state.filterCol;
  if (!col) return;
  state.colFilters[col] = null;
  closeFilter();
  saveUiPrefs();
  renderTable();
}

async function reload() {
  const data = await window.reviewApi.loadResults();
  state.rows = data.rows || [];
  state.byId = new Map(state.rows.map((r) => [r.id, r]));
  state.dirty = false;
  renderTable();
  if (state.selectedId && state.byId.has(state.selectedId)) {
    selectRow(state.selectedId);
  } else if (filteredRows()[0]) {
    selectRow(filteredRows()[0].id);
  }
  updateStatus("loaded");
}

function wire() {
  document.getElementById("hideEmptyHost").addEventListener("change", (e) => {
    state.hideEmptyHost = e.target.checked;
    saveUiPrefs();
    renderTable();
  });
  document.getElementById("btnClearFilters").addEventListener("click", () => {
    for (const k of Object.keys(state.colFilters)) state.colFilters[k] = null;
    saveUiPrefs();
    renderTable();
  });
  document.getElementById("btnReload").addEventListener("click", () => reload());
  document.getElementById("btnSave").addEventListener("click", () => saveNow());

  document.querySelectorAll(".col-filter").forEach((btn) => {
    btn.addEventListener("click", (e) => {
      e.stopPropagation();
      openFilter(btn.dataset.col, btn);
    });
  });

  document.getElementById("filterSearch").addEventListener("input", rebuildFilterChecks);
  document.getElementById("filterSelectAll").addEventListener("click", () => {
    const q = (document.getElementById("filterSearch").value || "").trim().toLowerCase();
    for (const [val] of state.filterDraft.entries()) {
      if (!q || val.toLowerCase().includes(q)) state.filterDraft.set(val, true);
    }
    rebuildFilterChecks();
  });
  document.getElementById("filterClearChecks").addEventListener("click", () => {
    const q = (document.getElementById("filterSearch").value || "").trim().toLowerCase();
    for (const [val] of state.filterDraft.entries()) {
      if (!q || val.toLowerCase().includes(q)) state.filterDraft.set(val, false);
    }
    rebuildFilterChecks();
  });
  document.getElementById("filterOk").addEventListener("click", (e) => {
    e.preventDefault();
    e.stopPropagation();
    applyFilterOk();
  });
  document.getElementById("filterCancel").addEventListener("click", (e) => {
    e.preventDefault();
    e.stopPropagation();
    closeFilter();
  });
  document.getElementById("filterClearCol").addEventListener("click", (e) => {
    e.preventDefault();
    e.stopPropagation();
    clearColFilter();
  });
  document.getElementById("filterBackdrop").addEventListener("mousedown", (e) => {
    e.preventDefault();
    closeFilter();
  });
  document.getElementById("filterPop").addEventListener("mousedown", (e) => {
    e.stopPropagation();
  });
  document.getElementById("filterSortAsc").addEventListener("click", (e) => {
    e.stopPropagation();
    if (!state.filterCol) return;
    state.sortCol = state.filterCol;
    state.sortAsc = true;
    closeFilter();
    saveUiPrefs();
    renderTable();
  });
  document.getElementById("filterSortDesc").addEventListener("click", (e) => {
    e.stopPropagation();
    if (!state.filterCol) return;
    state.sortCol = state.filterCol;
    state.sortAsc = false;
    closeFilter();
    saveUiPrefs();
    renderTable();
  });
  window.addEventListener("keydown", (e) => {
    if (!filterIsOpen()) return;
    if (e.key === "Escape") {
      e.preventDefault();
      closeFilter();
    }
  });

  document.getElementById("tbody").addEventListener("click", (e) => {
    const tr = e.target.closest("tr");
    if (tr?.dataset.id) selectRow(tr.dataset.id);
  });
  document.getElementById("tbody").addEventListener("dblclick", () => {
    const row = state.byId.get(state.selectedId);
    if (row) window.reviewApi.openExternal(row.youtubeUrl || `https://www.youtube.com/watch?v=${row.id}`);
  });

  document.getElementById("typeSelect").addEventListener("change", (e) => {
    mutateSelected((row) => {
      row.modType = e.target.value;
    });
  });
  document.getElementById("resultSelect").addEventListener("change", (e) => {
    mutateSelected((row) => {
      row.manualVerdict = e.target.value;
    });
  });
  document.getElementById("btnAuto").addEventListener("click", () => {
    mutateSelected((row) => {
      delete row.manualVerdict;
    });
  });
  document.getElementById("btnPass").addEventListener("click", () => {
    mutateSelected((row) => {
      row.manualVerdict = "PASS";
    });
  });
  document.getElementById("btnFail").addEventListener("click", () => {
    mutateSelected((row) => {
      row.manualVerdict = "FAIL";
    });
  });
  document.getElementById("btnYt").addEventListener("click", () => {
    const row = state.byId.get(state.selectedId);
    if (row) window.reviewApi.openExternal(row.youtubeUrl || `https://www.youtube.com/watch?v=${row.id}`);
  });
  document.getElementById("btnDl").addEventListener("click", () => {
    const row = state.byId.get(state.selectedId);
    const url = String(row?.downloadLink || "");
    if (url.startsWith("http")) window.reviewApi.openExternal(url);
    else alert("No download link on this row.");
  });
  window.addEventListener("keydown", (e) => {
    if (e.target.matches("input, select, textarea")) return;
    if (filterIsOpen()) return;
    const map = { 1: "character", 2: "stage", 3: "pack", 4: "tools", 5: "other" };
    if (map[e.key]) {
      document.getElementById("typeSelect").value = map[e.key];
      mutateSelected((row) => {
        row.modType = map[e.key];
      });
    } else if (e.key === "p" || e.key === "P") {
      mutateSelected((row) => {
        row.manualVerdict = "PASS";
      });
    } else if (e.key === "f" || e.key === "F") {
      mutateSelected((row) => {
        row.manualVerdict = "FAIL";
      });
    } else if (e.key === "a" || e.key === "A") {
      mutateSelected((row) => {
        delete row.manualVerdict;
      });
    }
  });
}

loadUiPrefs();
document.getElementById("hideEmptyHost").checked = state.hideEmptyHost;
wire();
reload();
