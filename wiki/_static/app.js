(function () {
  var content = document.getElementById("content");
  var nav = document.getElementById("sidebar-nav");
  var brandSub = document.querySelector(".brand .sub");

  function docs() {
    return window.SSF2_DOCS || null;
  }

  function hereName() {
    var path = (location.pathname || "").replace(/\/+$/, "");
    var name = path.split("/").pop();
    if (!name || name.indexOf(".") < 0) return "index.html";
    return name;
  }

  function pageFile(file) {
    if (!file || file.indexOf("Dev Wiki/") === 0 || file.indexOf("Private Wiki/") === 0 || file.indexOf("My Tutorials/") === 0) return "";
    return file.split("/").pop().replace(/\.md$/i, "") + ".html";
  }

  function pageHref(file) {
    var html = pageFile(file);
    if (html) return html;
    return "index.html#/" + encodeURIComponent(file);
  }

  function fileForHtmlName(htmlName) {
    if (!htmlName || htmlName === "index.html") return "";
    var data = docs();
    if (!data || !data.sections) return "";
    for (var i = 0; i < data.sections.length; i++) {
      var pages = data.sections[i].pages || [];
      for (var j = 0; j < pages.length; j++) {
        if (pageFile(pages[j].file) === htmlName) return pages[j].file;
      }
    }
    return "";
  }

  function route() {
    var hash = location.hash || "";
    if (hash && hash.indexOf("#/") !== 0) {
      var stay = document.documentElement.getAttribute("data-page") || fileForHtmlName(hereName());
      if (stay) return showPage(stay, decodeURIComponent(hash.slice(1)));
    }
    var raw = (hash || "#/").replace(/^#\/?/, "");
    var anchor = "";
    var cut = raw.indexOf("#");
    if (cut >= 0) {
      anchor = decodeURIComponent(raw.slice(cut + 1));
      raw = raw.slice(0, cut);
    }
    if (!raw) {
      var forced = document.documentElement.getAttribute("data-page") || fileForHtmlName(hereName());
      if (forced) return showPage(forced, anchor);
      return showHome();
    }
    var file = decodeURIComponent(raw);
    var html = pageFile(file);
    if (html && hereName() !== html) {
      location.replace(html + (anchor ? "#" + encodeURIComponent(anchor) : ""));
      return;
    }
    return showPage(file, anchor);
  }

  function showError(msg) {
    content.innerHTML =
      "<h1>Docs error</h1><div class='warning'><p>" +
      msg +
      "</p><p>From <code>shell-dev\\docs</code> double-click <code>Open Docs.bat</code> to rebuild.</p></div>";
  }

  var QUESTIONS = [
    ["how do I install or set up Mod Manager", "Start Here/setup.md"],
    ["what are all the buttons in Mod Manager", "Start Here/launcher-overview.md"],
    ["hotkeys shortcuts troubleshooting FAQ", "Start Here/shortcuts-and-faq.md"],
    ["how do I join the discord", "Start Here/discord.md"],
    ["walkthrough: how do I build my first mod pack", "Walkthroughs/first-mod-pack.md"],
    ["walkthrough: how do I make a custom stage and menu background", "Walkthroughs/custom-stage-and-menu-bg.md"],
    ["walkthrough: how do I set up optimal settings and match recording", "Walkthroughs/perfect-setup-and-recording.md"],
    ["walkthrough: how do I port Rivals of Aether Crusade or 0.9b mods", "Walkthroughs/port-roa-crusade-09b.md"],
    ["walkthrough: how do I texture a 3D stage", "Walkthroughs/textured-stage-guide.md"],
    ["how do I download and install mods", "Mod Manager/download-mods.md"],
    ["how do I use 1-Click or download queue", "Mod Manager/download-mods.md"],
    ["how do I port Rivals of Aether stages or buddies", "Mod Manager/porting-roa.md"],
    ["how do I port Super Smash Bros. Crusade stages", "Mod Manager/porting-crusade.md"],
    ["how do I port MUGEN stages", "Experimental/porting-mugen.md"],
    ["how do I play legacy SSF2 v0.9b characters or stages", "Mod Manager/playing-09b-mods.md"],
    ["how do I turn mods on off or stack Echo fighters", "Mod Manager/manage-mods.md"],
    ["how do I edit Voice Alts or copy credits", "Mod Manager/manage-mods.md"],
    ["how do I configure a match or skip menus", "Mod Manager/configure.md"],
    ["how do I change themes settings or update channels", "Mod Manager/settings-and-updates.md"],
    ["what does SSF2 Shell add or how do I open Mod Menu", "SSF2 Shell/in-game-features.md"],
    ["how do I download Voices Plus or change announcer", "SSF2 Shell/in-game-features.md"],
    ["how do I rearrange or edit Character Select", "SSF2 Shell/character-select-editor.md"],
    ["how do I rearrange or edit Stage Select", "SSF2 Shell/stage-select-editor.md"],
    ["how do I set up custom music upload tracks or use My Jukebox", "SSF2 Shell/music-player.md"],
    ["how do I make a custom fighter skin costume recolor or use Palette Maker", "SSF2 Shell/costume-recolors.md"],
    ["how do I change stage backgrounds or camera background", "SSF2 Shell/stage-backgrounds.md"],
    ["how do I change the menu background", "SSF2 Shell/menu-background.md"],
    ["how do I change or preview game intros", "SSF2 Shell/game-intros.md"],
    ["how do I set controller profiles nametags auto-tag or rumble", "SSF2 Shell/controls-nametags-rumble.md"],
    ["how do I auto-record matches to MP4 video", "SSF2 Shell/match-recording.md"],
    ["how do I browse filter or play Vault .ssfrec replays", "SSF2 Shell/vault-replays.md"],
    ["how do I play Classic Mode Plus Peril Roulette or custom solo modes", "SSF2 Shell/classic-mode-plus.md"],
    ["how do I download or equip in-game Buddies", "SSF2 Shell/buddies.md"],
    ["how do I turn on GPU fullscreen upscaling 1x 2x", "SSF2 Shell/performance-and-fullscreen.md"],
    ["how do I start making mods", "Make Mods/make-mods.md"],
    ["how do I make my first character mod create or clone a fighter", "Make Mods/add-character.md"],
    ["how do I edit a CSS icon", "Make Mods/edit-css-icon.md"],
    ["how do I create or clone a stage", "Make Mods/add-stage.md"],
    ["how do I create or make my first buddy mod", "Make Mods/create-a-buddy.md"],
    ["how do I make my first custom event mod", "Make Mods/add-event.md"],
    ["how do I compile an event", "Make Mods/compile-event.md"],
    ["how do I import a character SWF or SSF", "Make Mods/import-character.md"],
    ["how do I import a stage SWF or SSF", "Make Mods/import-stage.md"],
    ["how do I import a mod pack archive or folder", "Make Mods/import-mod-pack.md"],
    ["how do I package a mod or upload to GameBanana", "Make Mods/package-mods.md"],
    ["how do I convert a SWF or SSF to FLA", "Advanced/convert-to-fla.md"],
    ["how do I compile a mod folder", "Advanced/compile-mod-folder.md"],
    ["how do I use Pressor to compress or decompress SSF", "Advanced/pressor.md"],
    ["how do I use Debug mode logs or hitbox viewer", "Advanced/debug-and-hitboxes.md"],
    ["how do I contribute or set up Developer Setup", "Advanced/developer-setup.md"],
    ["how do I build my first 3D stage Target Test or use Stage Builder", "Experimental/stage-builder.md"],
    ["how do I use Peptide to edit characters or stages", "Experimental/peptide.md"],
    ["how do I switch to the Experimental update channel", "Experimental/experimental-channel.md"]
  ];

  function localStore() {
    try { return JSON.parse(localStorage.getItem("ssf2-wiki-local") || "{}"); }
    catch (e) { return {}; }
  }

  function saveLocal(store) {
    localStorage.setItem("ssf2-wiki-local", JSON.stringify(store));
  }

  function loadBundle() {
    var data = docs();
    if (!data || !data.sections) {
      throw new Error("content.js missing or empty");
    }
    data = JSON.parse(JSON.stringify(data));
    data.pages = data.pages || {};
    var store = localStore();
    var mine = [];
    Object.keys(store).forEach(function (file) {
      var item = store[file];
      if (!item || !item.md) return;
      data.pages[file] = item.md;
      var title = "My article";
      var m = item.md.match(/^title:\s*(.+)$/m);
      if (m) title = m[1].trim();
      mine.push({ file: file, title: title, summary: "Saved on this computer.", order: 10 });
    });
    if (mine.length) {
      data.sections = data.sections.concat([{ id: "My Tutorials", title: "My Tutorials", pages: mine }]);
    }
    return data;
  }

  function navLabel(title, selected) {
    var text = escape(title);
    var holiday = selected && window.wikiHoliday && window.wikiHoliday(new Date());
    if (holiday) text += ' <span class="holiday-mark" aria-hidden="true">' + holiday.mark + "</span>";
    return text;
  }

  function loadNavState() {
    try { return JSON.parse(sessionStorage.getItem("wiki-nav-sections") || "{}"); }
    catch (e) { return {}; }
  }

  function saveNavState(state) {
    try { sessionStorage.setItem("wiki-nav-sections", JSON.stringify(state)); } catch (e) {}
  }

  function buildNav(manifest, currentFile) {
    var html = "";
    var homeOn = !currentFile;
    html += '<a href="index.html"' + (homeOn ? ' class="current"' : "") + ">" + navLabel("Home", homeOn) + "</a>";
    var devOn = localStorage.getItem("wiki-dev") === "1";
    var saved = loadNavState();
    (manifest.sections || []).forEach(function (sec) {
      if (sec.id === "Dev Wiki" && !devOn) return;
      var visiblePages = (sec.pages || []).filter(function (p) { return p.nav !== false; });
      if (!visiblePages.length) return;
      var hasCurrent = visiblePages.some(function (p) { return p.file === currentFile; });
      var defaultOpen = hasCurrent || sec.id === "Start Here" || (!currentFile && (sec.id === "Walkthroughs" || sec.id === "Mod Manager" || sec.id === "SSF2 Shell"));
      var isOpen = hasCurrent ? true : (saved[sec.id] !== undefined ? !!saved[sec.id] : defaultOpen);
      var isExpSec = sec.id === "Experimental";
      html +=
        '<div class="nav-sec' + (isOpen ? " open" : "") + (isExpSec ? " nav-sec-exp" : "") + '" data-sec="' + escape(sec.id) + '">' +
        '<button type="button" class="section-toggle" aria-expanded="' + (isOpen ? "true" : "false") + '">' +
        '<span class="section-chev" aria-hidden="true">' + (isOpen ? "▾" : "▸") + "</span>" +
        '<span class="section-title">' + escape(sec.title) + "</span>" +
        (isExpSec ? '<span class="badge-exp-sm">EXP</span>' : '<span class="section-count">' + visiblePages.length + "</span>") +
        "</button>" +
        '<div class="section-links"' + (isOpen ? "" : " hidden") + ">";
      var lastGroup = "";
      visiblePages.forEach(function (p) {
        var g = p.group || "";
        if (g && g !== lastGroup) {
          html += '<div class="group">' + escape(g) + "</div>";
          lastGroup = g;
        }
        var on = p.file === currentFile;
        html +=
          '<a href="' +
          pageHref(p.file) +
          '"' +
          (on ? ' class="current"' : "") +
          ">" +
          navLabel(p.title, on) +
          "</a>";
      });
      html += "</div></div>";
    });
    nav.innerHTML = html;
    nav.querySelectorAll(".section-toggle").forEach(function (btn) {
      btn.addEventListener("click", function () {
        var wrap = btn.parentElement;
        var links = wrap.querySelector(".section-links");
        var chev = btn.querySelector(".section-chev");
        var open = !wrap.classList.contains("open");
        wrap.classList.toggle("open", open);
        btn.setAttribute("aria-expanded", open ? "true" : "false");
        if (links) links.hidden = !open;
        if (chev) chev.textContent = open ? "▾" : "▸";
        var st = loadNavState();
        st[wrap.getAttribute("data-sec")] = open;
        saveNavState(st);
      });
    });
    restoreNavScroll();
  }

  function saveNavScroll() {
    if (!nav) return;
    sessionStorage.setItem("wiki-nav-scroll", String(nav.scrollTop));
  }

  function restoreNavScroll() {
    if (!nav) return;
    var saved = sessionStorage.getItem("wiki-nav-scroll");
    if (saved == null) return;
    var y = parseInt(saved, 10);
    if (isNaN(y)) return;
    nav.scrollTop = y;
    requestAnimationFrame(function () { nav.scrollTop = y; });
  }

  function escape(s) {
    return String(s)
      .replace(/&/g, "&amp;")
      .replace(/</g, "&lt;")
      .replace(/>/g, "&gt;")
      .replace(/"/g, "&quot;");
  }

  function showHome() {
    try {
      var manifest = loadBundle();
      buildNav(manifest, null);
      if (brandSub) brandSub.textContent = "Wiki";
      document.title = "SSF2 Mod Manager Wiki";
      var parts = [];
      parts.push("<h1>SSF2 Mod Manager Wiki</h1>");
      parts.push(
        '<p class="lead">Step-by-step guides for <strong>SSF2 Mod Manager</strong> and every feature <strong>SSF2 Shell</strong> adds on top of Super Smash Flash 2.</p>'
      );
      parts.push(
        '<div class="quickstart-grid">' +
          '<a class="quickstart-card" href="' + pageHref("Start Here/setup.md") + '"><strong>1. Install &amp; Play</strong><span>Download, unzip, and launch modded SSF2 in under a minute.</span></a>' +
          '<a class="quickstart-card" href="' + pageHref("Mod Manager/download-mods.md") + '"><strong>2. Get Mods</strong><span>Browse, search, paste links, or 1-Click install characters, stages &amp; more.</span></a>' +
          '<a class="quickstart-card" href="' + pageHref("SSF2 Shell/in-game-features.md") + '"><strong>3. Explore SSF2 Shell</strong><span>In-game Mod Menu, Jukebox, Custom Colors, Editors, Replays &amp; GPU Fullscreen.</span></a>' +
          '<a class="quickstart-card" href="' + pageHref("Start Here/shortcuts-and-faq.md") + '"><strong>4. Hotkeys &amp; Fixes</strong><span>Every keyboard/controller shortcut plus fixes for common issues.</span></a>' +
        "</div>"
      );

      var featuredWalkthroughs = [
        { file: "Walkthroughs/first-mod-pack.md", tag: "Starter Pack", title: "Build Your First Mod Pack", summary: "Download mods, stack Echo fighters, and launch a clean custom roster." },
        { file: "Walkthroughs/custom-stage-and-menu-bg.md", tag: "Visuals", title: "Custom Stage & Menu Backgrounds", summary: "Swap stage skyboxes, full-stage art, and your main menu backdrop." },
        { file: "Walkthroughs/perfect-setup-and-recording.md", tag: "Setup & Video", title: "Perfect Setup & Match Recording", summary: "Dial in controls, GPU fullscreen upscaling, and automatic MP4 match replays." },
        { file: "Walkthroughs/port-roa-crusade-09b.md", tag: "Porting", title: "Port RoA, Crusade & v0.9b Mods", summary: "Bring Rivals of Aether, Crusade, and legacy v0.9b content into SSF2." },
        { file: "Walkthroughs/textured-stage-guide.md", tag: "3D Stages", title: "Textured 3D Stage Guide", summary: "Apply custom PNG/JPG textures, tiled 3D faces, and UV fit in Stage Builder." }
      ];
      var pageLookup = {};
      (manifest.sections || []).forEach(function (sec) {
        (sec.pages || []).forEach(function (p) { pageLookup[p.file] = p; });
      });
      var hasWalkthroughSec = (manifest.sections || []).some(function (s) { return s.id === "Walkthroughs"; });
      var wtCards = featuredWalkthroughs.map(function (item) {
        var meta = pageLookup[item.file];
        var t = (meta && meta.title) || item.title;
        var s = (meta && meta.summary) || item.summary;
        return (
          '<a class="walkthrough-card" href="' + pageHref(item.file) + '">' +
            '<span class="wt-tag">' + escape(item.tag) + "</span>" +
            "<strong>" + escape(t) + "</strong>" +
            '<span class="wt-desc">' + escape(s) + "</span>" +
            '<span class="wt-cta">Follow step by step &rarr;</span>' +
          "</a>"
        );
      });
      parts.push(
        '<section class="walkthrough-shelf" aria-label="Follow-Along Walkthroughs">' +
          '<div class="walkthrough-shelf-head">' +
            '<div class="walkthrough-shelf-title">' +
              '<h2>Follow-Along Walkthroughs <span class="wt-pill">No YouTube Needed</span></h2>' +
              '<p>Cross-feature walkthrough bundles below &mdash; and <strong>every feature page</strong> in this wiki now includes an interactive Step-by-Step Guide built right in.</p>' +
            "</div>" +
            (hasWalkthroughSec ? '<a class="wt-all-link" href="#sec-walkthroughs">All Walkthroughs &darr;</a>' : "") +
          "</div>" +
          '<div class="walkthrough-shelf-grid">' + wtCards.join("") + "</div>" +
        "</section>"
      );

      parts.push(
        '<div class="tip"><strong>Get the build</strong> from ' +
          '<a href="https://github.com/SSF2-Mods-Official/SSF2-Mod-Manager-Build/releases/latest">GitHub Releases (latest)</a> · ' +
          '<a href="' + pageHref("Start Here/discord.md") + '">Join the SSF2 Mods Official Discord</a>.</div>'
      );

      (manifest.sections || []).forEach(function (sec) {
        if (sec.id === "Dev Wiki" && localStorage.getItem("wiki-dev") !== "1") return;
        var isExpSec = sec.id === "Experimental";
        var secSlug = "sec-" + String(sec.id || "").toLowerCase().replace(/[^a-z0-9]+/g, "-").replace(/^-|-$/g, "");
        parts.push(
          '<h2 id="' + escape(secSlug) + '">' +
            escape(sec.title) +
            (isExpSec ? ' <span class="badge-exp">Experimental</span>' : "") +
            "</h2>"
        );
        if (isExpSec) {
          parts.push(
            '<div class="exp-banner"><strong>Experimental Features.</strong> Everything in this section is under active development, may change between updates, or may require the Experimental update channel.</div>'
          );
        }
        var lastGroup = "";
        var open = false;
        (sec.pages || []).forEach(function (p) {
          if (p.nav === false) return;
          var g = p.group || "";
          if (!open || g !== lastGroup) {
            if (open) parts.push("</div>");
            if (g) parts.push("<h3>" + escape(g) + "</h3>");
            parts.push('<div class="cards">');
            open = true;
            lastGroup = g;
          }
          parts.push(
            '<a class="card' + (p.experimental ? " card-exp" : "") + '" href="' +
              pageHref(p.file) +
              '"><strong>' +
              escape(p.title) +
              (p.experimental && !isExpSec ? ' <span class="badge-exp">Experimental</span>' : "") +
              "</strong><span>" +
              escape(p.summary || "") +
              "</span></a>"
          );
        });
        if (open) parts.push("</div>");
      });

      if (!(manifest.sections || []).length) {
        parts.push(
          '<div class="warning"><p>No doc sections found. Add folders like <code>Start Here</code> with <code>.md</code> files, then run <code>Open Docs.bat</code>.</p></div>'
        );
      }

      content.innerHTML = parts.join("\n");
    } catch (err) {
      showError(escape(err.message || String(err)));
    }
  }

  function showPage(file, anchor) {
    try {
      var manifest = loadBundle();
      var raw = (manifest.pages && manifest.pages[file]) || null;
      if (raw == null) {
        throw new Error("Unknown page: " + file + " — run Open Docs.bat after adding .md files");
      }
      buildNav(manifest, file);
      renderArticle(file, raw);
      var target = anchor ? document.getElementById(anchor) : null;
      if (target) target.scrollIntoView();
      else window.scrollTo(0, 0);
    } catch (err) {
      showError(escape(err.message || String(err)));
    }
  }

  function renderArticle(file, raw) {
    var parsed = Ssf2DocsMd.parseFrontMatter(raw);
    var title = parsed.meta.title || file;
    if (brandSub) brandSub.textContent = title;
    document.title = title + " — SSF2 Mod Manager Wiki";
    var isExp = file.indexOf("Experimental/") === 0 || String(parsed.meta.experimental || "").toLowerCase() === "true";
    var expBanner = isExp
      ? '<div class="exp-banner"><strong>Experimental Build Feature.</strong> This feature is currently in the Experimental build (not yet in Stable) and may change or have bugs. Switch channels in Settings &rarr; Advanced &rarr; Update channel to try it.</div>'
      : "";
    var bodyHtml = Ssf2DocsMd.renderMarkdown(parsed.body);
    content.innerHTML =
      '<article class="article"><h1>' +
      escape(title) +
      (isExp ? ' <span class="badge-exp">Experimental</span>' : "") +
      "</h1>" +
      (parsed.meta.summary ? '<p class="lead">' + escape(parsed.meta.summary) + "</p>" : "") +
      expBanner +
      '<div class="jump-bar" id="jump-bar" hidden></div>' +
      bodyHtml +
      "</article>";
    var h1s = content.querySelectorAll("article h1");
    if (h1s.length > 1) h1s[1].remove();
    fixLinks(file);
    enhanceArticle();
    if (window.wiki) mountPageFoot(file, raw);
    else mountSiteFoot(file, raw);
    if (sessionStorage.getItem("wiki-open-edit") === file) {
      sessionStorage.removeItem("wiki-open-edit");
      openEditor(file, raw);
    }
  }

  function mountSiteFoot(file, raw) {
    var item = localStore()[file];
    if (!item) return;
    var record = { userMade: true, entries: item.entries && item.entries.length ? item.entries : [{ author: "You", note: "Created", at: "" }] };
    var foot = document.createElement("div");
    foot.className = "page-foot";
    var hist = historyHtml(versionRows(record));
    var html = hist ? '<section class="history">' + hist + "</section>" : "";
    html += '<div class="page-actions"><button type="button" id="edit-page">Edit</button>';
    html += '<button type="button" id="dl-page">Download</button>';
    html += '<button type="button" class="danger" id="del-page">Delete</button></div>';
    foot.innerHTML = html;
    content.appendChild(foot);
    var edit = foot.querySelector("#edit-page");
    if (edit) edit.addEventListener("click", function () { openEditor(file, raw); });
    var dl = foot.querySelector("#dl-page");
    if (dl) dl.addEventListener("click", function () { downloadArticle(file, raw); });
    var del = foot.querySelector("#del-page");
    if (del) {
      del.addEventListener("click", function () {
        askConfirm("Delete this page?", "Delete").then(function (ok) {
          if (!ok) return;
          var store = localStore();
          delete store[file];
          saveLocal(store);
          if (location.hash === "#/" || location.hash === "") route();
          else location.hash = "#/";
        });
      });
    }
  }

  function pictureSrc(file, rel) {
    var raw = String(rel || "").trim();
    if (!raw) return "";
    if (/^(https?:|data:|blob:)/i.test(raw)) return raw;
    var clean = raw.replace(/\\/g, "/").replace(/[?#].*$/, "");
    var name = clean.split("/").pop();
    var item = localStore()[file];
    if (item && item.images && item.images[name]) return item.images[name];
    var sub = name;
    var match = clean.match(/(?:^|\/)_images\/(.+)$/i);
    if (match && match[1]) sub = match[1];
    var enc = sub.split("/").map(encodeURIComponent).join("/");
    if (location.protocol === "file:") return "../_images/" + enc;
    return "images/" + enc;
  }

  function fixLinks(file) {
    var baseDir = file.replace(/[^/]+$/, "");
    content.querySelectorAll("img[data-rel]").forEach(function (img) {
      img.setAttribute("src", pictureSrc(file, img.getAttribute("data-rel") || ""));
    });
    content.querySelectorAll('a[href^="#md-rel:"]').forEach(function (a) {
      var rel = decodeURIComponent(a.getAttribute("href").slice(8));
      var hashIdx = rel.indexOf("#");
      var relPath = hashIdx >= 0 ? rel.slice(0, hashIdx) : rel;
      var relHash = hashIdx >= 0 ? rel.slice(hashIdx) : "";
      a.setAttribute("href", pageHref(resolveRel(baseDir, relPath)) + relHash);
    });
    content.querySelectorAll("a[href]").forEach(function (a) {
      var href = a.getAttribute("href") || "";
      if (href.charAt(0) === "#" && href.indexOf("#/") !== 0 && href.indexOf("#md-rel:") !== 0) {
        var share = pageFile(file);
        if (share && hereName() === share) a.setAttribute("href", href);
        else if (share) a.setAttribute("href", share + href);
        else a.setAttribute("href", "index.html#/" + encodeURIComponent(file) + href);
      }
    });
  }

  function resolveRel(baseDir, rel) {
    var parts = (baseDir + rel).split("/");
    var out = [];
    parts.forEach(function (p) {
      if (p === "" || p === ".") return;
      if (p === "..") out.pop();
      else out.push(p);
    });
    return out.join("/");
  }

  function versionRows(record) {
    var entries = (record && record.entries) || [];
    var userMade = !!(record && record.userMade);
    var rows = entries.map(function (row, i) {
      return {
        version: entries.length - i + (userMade ? 0 : 1),
        author: row.author,
        note: row.note,
        at: row.at
      };
    });
    return rows;
  }

  function historyHtml(rows) {
    if (!rows.length) return "";
    return (
      "<h2>Changelog</h2><ul>" +
      rows
        .map(function (row) {
          return (
            "<li><strong>Version " +
            row.version +
            "</strong> " +
            escape(row.author || "") +
            " — " +
            escape(row.note || "") +
            (row.at ? " <span>" + escape(row.at) + "</span>" : "") +
            "</li>"
          );
        })
        .join("") +
      "</ul>"
    );
  }

  function mountPageFoot(file, raw) {
    var foot = document.createElement("div");
    foot.className = "page-foot";
    foot.innerHTML = '<section class="history"><p>Loading history…</p></section>';
    content.appendChild(foot);
    window.wiki.history(file).then(function (record) {
      var rows = versionRows(record);
      var html = historyHtml(rows);
      html += '<div class="page-actions"><button type="button" id="edit-page">Edit</button>';
      if (record && record.userMade) {
        html += '<button type="button" id="pkg-page">Download</button>';
        html += '<button type="button" class="danger" id="del-page">Delete</button>';
      }
      html += "</div>";
      foot.innerHTML = html;
      foot.querySelector("#edit-page").addEventListener("click", function () {
        openEditor(file, raw);
      });
      var pkg = foot.querySelector("#pkg-page");
      if (pkg) {
        pkg.addEventListener("click", function () {
          window.wiki.author().then(function (author) {
            return window.wiki.packagePage(file, author || "");
          }).catch(function (err) {
            showError(escape(err && err.message ? err.message : String(err)));
          });
        });
      }
      var del = foot.querySelector("#del-page");
      if (del) {
        del.addEventListener("click", function () {
          askConfirm("Delete this page?", "Delete").then(function (ok) {
            if (!ok) return;
            window.wiki.deletePage(file).then(function () {
              location.hash = "#/";
              location.reload();
            }).catch(function (err) {
              showError(escape(err && err.message ? err.message : String(err)));
            });
          });
        });
      }
    });
  }

  function openEditor(file, raw) {
    content.innerHTML = "";
    var editor = document.createElement("div");
    editor.className = "md-editor";
    editor.innerHTML =
      '<div class="md-toolbar">' +
      '<div class="md-modes">' +
      '<button type="button" data-mode="write" class="on">Write</button>' +
      '<button type="button" data-mode="preview">Preview</button>' +
      "</div>" +
      '<div class="md-tools">' +
      '<button type="button" data-act="h1" title="Heading 1">H1</button>' +
      '<button type="button" data-act="h2" title="Heading 2">H2</button>' +
      '<button type="button" data-act="h3" title="Heading 3">H3</button>' +
      '<button type="button" data-act="bold" title="Bold"><b>B</b></button>' +
      '<button type="button" data-act="italic" title="Italic"><i>I</i></button>' +
      '<button type="button" data-act="strike" title="Strikethrough"><s>S</s></button>' +
      '<button type="button" data-act="quote" title="Quote">“”</button>' +
      '<button type="button" data-act="code" title="Inline code">&lt;/&gt;</button>' +
      '<button type="button" data-act="fence" title="Code block">{ }</button>' +
      '<button type="button" data-act="link" title="Link">Link</button>' +
      '<button type="button" data-act="image" title="Image">Image</button>' +
      '<select id="edit-images" title="Insert an image"><option value="">Images</option></select>' +
      '<button type="button" data-act="ul" title="Bullet list">• List</button>' +
      '<button type="button" data-act="ol" title="Numbered list">1. List</button>' +
      '<button type="button" data-act="hr" title="Horizontal rule">―</button>' +
      '<button type="button" data-act="table" title="Table">Table</button>' +
      "</div>" +
      "</div>" +
      '<textarea id="edit-body" spellcheck="false"></textarea>' +
      '<div class="md-preview article" hidden></div>' +
      '<div class="md-footer">' +
      '<button type="button" id="edit-cancel">Cancel</button>' +
      '<button type="button" id="edit-save">Save</button>' +
      "</div>";
    content.appendChild(editor);
    var box = editor.querySelector("#edit-body");
    box.value = raw;
    var known = (window.wiki && window.wiki.images)
      ? window.wiki.images()
      : Promise.resolve(Object.keys((localStore()[file] && localStore()[file].images) || {}));
    known.then(function (names) {
      var sel = editor.querySelector("#edit-images");
      (names || []).forEach(function (name) {
        var opt = document.createElement("option");
        opt.value = name;
        opt.textContent = name;
        sel.appendChild(opt);
      });
    });

    function setMode(mode) {
      var write = mode !== "preview";
      box.hidden = !write;
      var preview = editor.querySelector(".md-preview");
      preview.hidden = write;
      editor.querySelectorAll(".md-modes button").forEach(function (b) {
        b.classList.toggle("on", b.getAttribute("data-mode") === mode);
      });
      if (!write) {
        var parsed = Ssf2DocsMd.parseFrontMatter(box.value);
        var title = parsed.meta.title || file;
        preview.innerHTML =
          "<h1>" +
          escape(title) +
          "</h1>" +
          (parsed.meta.summary ? '<p class="lead">' + escape(parsed.meta.summary) + "</p>" : "") +
          Ssf2DocsMd.renderMarkdown(parsed.body);
        var h1s = preview.querySelectorAll("h1");
        if (h1s.length > 1) h1s[1].remove();
        preview.querySelectorAll("img[data-rel]").forEach(function (img) {
          img.setAttribute("src", pictureSrc(file, img.getAttribute("data-rel") || ""));
        });
        initStepPlayers(preview);
        bindLightboxImages(preview);
      }
    }

    editor.querySelector(".md-modes").addEventListener("click", function (ev) {
      var mode = ev.target.getAttribute && ev.target.getAttribute("data-mode");
      if (mode) setMode(mode);
    });
    editor.querySelector(".md-tools").addEventListener("click", function (ev) {
      var act = ev.target.getAttribute && ev.target.getAttribute("data-act");
      if (!act && ev.target.parentElement) act = ev.target.parentElement.getAttribute("data-act");
      if (!act) return;
      applyAction(act);
    });
    editor.querySelector("#edit-images").addEventListener("change", function (ev) {
      if (!ev.target.value) return;
      insertImage(ev.target.value);
      ev.target.value = "";
    });
    editor.querySelector("#edit-cancel").addEventListener("click", function () {
      renderArticle(file, raw);
    });
    editor.querySelector("#edit-save").addEventListener("click", function () {
      if (!(window.wiki && window.wiki.savePage)) {
        askSiteSave().then(function (fields) {
          if (!fields) return;
          var store = localStore();
          var item = store[file] || { images: {} };
          item.md = box.value;
          item.entries = item.entries || [];
          item.entries.unshift({ at: new Date().toISOString(), author: fields.author, note: fields.note });
          store[file] = item;
          saveLocal(store);
          route();
        });
        return;
      }
      askSave().then(function (fields) {
        if (!fields) return;
        window.wiki
          .savePage(file, box.value, fields.author, fields.note)
          .then(function () {
            location.reload();
          })
          .catch(function (err) {
            showError(escape(err && err.message ? err.message : String(err)));
          });
      });
    });

    function applyAction(act) {
      if (act === "bold") return wrap("**", "**", "bold");
      if (act === "italic") return wrap("*", "*", "italic");
      if (act === "strike") return wrap("~~", "~~", "strike");
      if (act === "h1") return linePrefix("# ");
      if (act === "h2") return linePrefix("## ");
      if (act === "h3") return linePrefix("### ");
      if (act === "quote") return linePrefix("> ");
      if (act === "code") return wrap("`", "`", "code");
      if (act === "fence") return wrap("\n```\n", "\n```\n", "code");
      if (act === "link") return wrap("[", "](https://)", "text");
      if (act === "ul") return linePrefix("- ");
      if (act === "ol") return linePrefix("1. ");
      if (act === "hr") return insert("\n\n---\n\n");
      if (act === "table") {
        return insert("\n\n| Column | Column |\n| --- | --- |\n|  |  |\n\n");
      }
      if (act === "image") {
        if (window.wiki && window.wiki.pickImage) {
          window.wiki.pickImage().then(function (name) {
            if (!name) return;
            rememberImage(name);
            insertImage(name);
          });
          return;
        }
        var picker = document.createElement("input");
        picker.type = "file";
        picker.accept = "image/*";
        picker.addEventListener("change", function () {
          var picked = picker.files && picker.files[0];
          if (!picked) return;
          var reader = new FileReader();
          reader.onload = function () {
            var store = localStore();
            var item = store[file] || { md: box.value, images: {} };
            if (!item.images) item.images = {};
            item.images[picked.name] = reader.result;
            item.md = box.value;
            store[file] = item;
            saveLocal(store);
            rememberImage(picked.name);
            insertImage(picked.name);
          };
          reader.readAsDataURL(picked);
        });
        picker.click();
      }
    }

    function wrap(before, after, placeholder) {
      var start = box.selectionStart;
      var end = box.selectionEnd;
      var sel = box.value.slice(start, end) || placeholder;
      box.value = box.value.slice(0, start) + before + sel + after + box.value.slice(end);
      box.focus();
      box.selectionStart = start + before.length;
      box.selectionEnd = start + before.length + sel.length;
    }

    function linePrefix(prefix) {
      var start = box.selectionStart;
      var line = box.value.lastIndexOf("\n", start - 1) + 1;
      box.value = box.value.slice(0, line) + prefix + box.value.slice(line);
      box.focus();
      box.selectionStart = box.selectionEnd = start + prefix.length;
    }

    function insert(snippet) {
      var start = box.selectionStart;
      box.value = box.value.slice(0, start) + snippet + box.value.slice(start);
      box.focus();
      box.selectionStart = box.selectionEnd = start + snippet.length;
    }

    function rememberImage(name) {
      var sel = editor.querySelector("#edit-images");
      var opt = document.createElement("option");
      opt.value = name;
      opt.textContent = name;
      sel.appendChild(opt);
    }

    function insertImage(name) {
      var depth = file.split("/").length - 1;
      var rel = "../".repeat(Math.max(depth, 0)) + "_images/" + name;
      insert("\n![" + name + "](" + rel + ")\n");
    }
  }

  function askSiteSave() {
    var saved = "";
    try { saved = localStorage.getItem("ssf2-wiki-author") || ""; } catch (e) { saved = ""; }
    return askForm(
      "Save page",
      [
        { id: "author", label: "Author", value: saved },
        { id: "note", label: "What changed", value: "" }
      ],
      "Save"
    ).then(function (fields) {
      if (!fields) return null;
      if (!fields.author.trim() || !fields.note.trim()) {
        showError("Author and what changed are both required.");
        return null;
      }
      try { localStorage.setItem("ssf2-wiki-author", fields.author.trim()); } catch (e) {}
      return { author: fields.author.trim(), note: fields.note.trim() };
    });
  }

  function askSave() {
    return window.wiki.author().then(function (saved) {
      return askForm(
        "Save page",
        [
          { id: "author", label: "Author", value: saved || "" },
          { id: "note", label: "What changed", value: "" }
        ],
        "Save"
      ).then(function (fields) {
        if (!fields) return null;
        if (!fields.author.trim() || !fields.note.trim()) {
          showError("Author and what changed are both required.");
          return null;
        }
        return { author: fields.author.trim(), note: fields.note.trim() };
      });
    });
  }

  function askConfirm(title, okLabel) {
    return new Promise(function (resolve) {
      var back = document.createElement("div");
      back.className = "modal-back";
      back.innerHTML =
        '<form class="modal"><h2>' +
        escape(title) +
        '</h2><div class="modal-actions"><button type="button" class="ghost">Cancel</button><button type="submit" class="danger">' +
        escape(okLabel) +
        "</button></div></form>";
      document.body.appendChild(back);
      back.querySelector(".ghost").addEventListener("click", function () {
        back.remove();
        resolve(false);
      });
      back.querySelector("form").addEventListener("submit", function (ev) {
        ev.preventDefault();
        back.remove();
        resolve(true);
      });
    });
  }

  function askForm(title, fields, okLabel) {
    return new Promise(function (resolve) {
      var back = document.createElement("div");
      back.className = "modal-back";
      var html = '<form class="modal"><h2>' + escape(title) + "</h2>";
      fields.forEach(function (f) {
        if (f.type === "select") {
          html += "<label>" + escape(f.label) + '<select name="' + escape(f.id) + '">';
          (f.options || []).forEach(function (opt) {
            html += '<option value="' + escape(opt.id) + '">' + escape(opt.label) + "</option>";
          });
          html += "</select></label>";
          return;
        }
        html +=
          "<label>" +
          escape(f.label) +
          '<input name="' +
          escape(f.id) +
          '" value="' +
          escape(f.value || "") +
          '"></label>';
      });
      html +=
        '<div class="modal-actions"><button type="button" class="ghost">Cancel</button><button type="submit">' +
        escape(okLabel) +
        "</button></div></form>";
      back.innerHTML = html;
      document.body.appendChild(back);
      var form = back.querySelector("form");
      back.querySelector(".ghost").addEventListener("click", function () {
        back.remove();
        resolve(null);
      });
      form.addEventListener("submit", function (ev) {
        ev.preventDefault();
        var out = {};
        fields.forEach(function (f) {
          out[f.id] = form.elements[f.id].value;
        });
        back.remove();
        resolve(out);
      });
      var first = form.querySelector("input");
      if (first) first.focus();
    });
  }

  function crc32(bytes) {
    var table = crc32.table;
    if (!table) {
      table = crc32.table = new Uint32Array(256);
      for (var n = 0; n < 256; n++) {
        var c = n;
        for (var k = 0; k < 8; k++) c = (c & 1) ? (0xedb88320 ^ (c >>> 1)) : (c >>> 1);
        table[n] = c;
      }
    }
    var crc = 0xffffffff;
    for (var i = 0; i < bytes.length; i++) crc = table[(crc ^ bytes[i]) & 255] ^ (crc >>> 8);
    return (crc ^ 0xffffffff) >>> 0;
  }

  function u16(view, o, v) { view.setUint16(o, v, true); }
  function u32(view, o, v) { view.setUint32(o, v, true); }

  function zipStore(files) {
    var enc = new TextEncoder();
    var locals = [];
    var central = [];
    var offset = 0;
    files.forEach(function (f) {
      var name = enc.encode(f.name);
      var data = f.data;
      var crc = crc32(data);
      var local = new DataView(new ArrayBuffer(30));
      u32(local, 0, 0x04034b50);
      u16(local, 4, 20);
      u32(local, 14, crc);
      u32(local, 18, data.length);
      u32(local, 22, data.length);
      u16(local, 26, name.length);
      var cen = new DataView(new ArrayBuffer(46));
      u32(cen, 0, 0x02014b50);
      u16(cen, 4, 20);
      u16(cen, 6, 20);
      u32(cen, 16, crc);
      u32(cen, 20, data.length);
      u32(cen, 24, data.length);
      u16(cen, 28, name.length);
      u32(cen, 42, offset);
      locals.push(new Uint8Array(local.buffer), name, data);
      central.push(new Uint8Array(cen.buffer), name);
      offset += 30 + name.length + data.length;
    });
    var centralStart = offset;
    var centralSize = 0;
    central.forEach(function (p) { centralSize += p.length; });
    var end = new DataView(new ArrayBuffer(22));
    u32(end, 0, 0x06054b50);
    u16(end, 8, files.length);
    u16(end, 10, files.length);
    u32(end, 12, centralSize);
    u32(end, 16, centralStart);
    var chunks = locals.concat(central, [new Uint8Array(end.buffer)]);
    var total = chunks.reduce(function (n, p) { return n + p.length; }, 0);
    var out = new Uint8Array(total);
    var at = 0;
    chunks.forEach(function (p) { out.set(p, at); at += p.length; });
    return out;
  }

  function tutorialMarkdown(title, template) {
    var safe = String(title).replace(/[\r\n]/g, " ");
    if (template === "reference") {
      return "---\ntitle: " + safe + "\nsummary: One line on what this page is for.\norder: 50\n---\n\n# " + safe + "\n\n## Info\n\n| " + safe + " |\n| --- |\n| Field | Value |\n| Related | [Another page](another-page.md) |\n\nOne sentence on what this page is for.\n\n## Contents\n\n1. [How it works](#how-it-works)\n2. [References](#references)\n\n## How it works\n\n| Function | What it does | Log line |\n| --- | --- | --- |\n| `name` | What it does. | `log line` |\n\n## References\n\n1. [Another page](another-page.md) — what that page is for.\n";
    }
    return "---\ntitle: " + safe + "\nsummary: One line on what this page is for.\norder: 10\n---\n\nOne sentence on what the reader does here.\n\n## First step\n\nWrite the step.\n\n## Next step\n\nWrite the next step.\n";
  }

  function downloadArticle(file, raw) {
    var store = localStore()[file] || {};
    var files = [{ name: "article.md", data: new TextEncoder().encode(raw) }];
    var images = store.images || {};
    Object.keys(images).forEach(function (name) {
      var m = String(images[name]).match(/^data:[^;]+;base64,(.+)$/);
      if (!m) return;
      var bin = atob(m[1]);
      var bytes = new Uint8Array(bin.length);
      for (var i = 0; i < bin.length; i++) bytes[i] = bin.charCodeAt(i);
      files.push({ name: "images/" + name, data: bytes });
    });
    var blob = new Blob([zipStore(files)], { type: "application/zip" });
    var a = document.createElement("a");
    a.href = URL.createObjectURL(blob);
    a.download = (file.split("/").pop() || "article").replace(/\.md$/, "") + ".zip";
    a.click();
    setTimeout(function () { URL.revokeObjectURL(a.href); }, 1000);
  }

  function findLocal(bytes, sig) {
    for (var i = 0; i < bytes.length - 4; i++) {
      if (bytes[i] === sig[0] && bytes[i + 1] === sig[1] && bytes[i + 2] === sig[2] && bytes[i + 3] === sig[3])
        return i;
    }
    return -1;
  }

  async function unzip(bytes) {
    var out = [];
    var i = 0;
    while (i + 30 < bytes.length) {
      if (bytes[i] !== 0x50 || bytes[i + 1] !== 0x4b || bytes[i + 2] !== 0x03 || bytes[i + 3] !== 0x04) break;
      var view = new DataView(bytes.buffer, bytes.byteOffset + i);
      var method = view.getUint16(8, true);
      var comp = view.getUint32(18, true);
      var nameLen = view.getUint16(26, true);
      var extra = view.getUint16(28, true);
      var name = new TextDecoder().decode(bytes.subarray(i + 30, i + 30 + nameLen));
      var start = i + 30 + nameLen + extra;
      var data = bytes.subarray(start, start + comp);
      if (method === 8 && typeof DecompressionStream !== "undefined") {
        var ds = new DecompressionStream("deflate-raw");
        var stream = new Blob([data]).stream().pipeThrough(ds);
        data = new Uint8Array(await new Response(stream).arrayBuffer());
      }
      if (name && !name.endsWith("/")) out.push({ name: name, data: data });
      i = start + comp;
    }
    return out;
  }

  function mountCorner() {
    var search = document.getElementById("wiki-search");
    var hits = document.getElementById("wiki-hits");

    function exactFile(text) {
      var q = (text || "").trim().toLowerCase();
      if (!q) return "";
      for (var i = 0; i < QUESTIONS.length; i++) {
        if (QUESTIONS[i][0].toLowerCase() === q) return QUESTIONS[i][1];
      }
      var found = "";
      try {
        var bundle = loadBundle();
        (bundle.sections || []).forEach(function (sec) {
          (sec.pages || []).forEach(function (p) {
            if (p.nav === false) return;
            if (!found && (p.title || "").toLowerCase() === q) found = p.file;
          });
        });
      } catch (e2) { /* ignore */ }
      return found;
    }

    function bestFile(text) {
      var exact = exactFile(text);
      if (exact) return exact;
      var q = (text || "").trim().toLowerCase();
      if (q.length < 2) return "";
      var best = null;
      QUESTIONS.forEach(function (row) {
        if (row[0].toLowerCase().indexOf(q) >= 0 && (!best || row[0].length < best[0].length)) best = row;
      });
      return best ? best[1] : "";
    }

    function openFile(file) {
      if (!file) return;
      if (hits) hits.innerHTML = "";
      var html = pageFile(file);
      if (html) {
        if (hereName() === html) route();
        else location.href = html;
        return;
      }
      var next = "#/" + encodeURIComponent(file);
      if (location.hash !== next) location.hash = next;
      else route();
    }

    function matchingRows(q) {
      var rows = [];
      var seen = {};
      function add(label, file) {
        var key = label.toLowerCase();
        if (!label || seen[key]) return;
        seen[key] = 1;
        rows.push({ label: label, file: file });
      }
      QUESTIONS.forEach(function (row) {
        if (!q || row[0].toLowerCase().indexOf(q) >= 0) add(row[0], row[1]);
      });
      if (q) {
        try {
          var manifest = loadBundle();
          (manifest.sections || []).forEach(function (sec) {
            (sec.pages || []).forEach(function (p) {
              if (p.nav === false) return;
              if ((p.title || "").toLowerCase().indexOf(q) >= 0) add(p.title, p.file);
            });
          });
        } catch (e) { /* bundle not ready */ }
      }
      return rows;
    }

    function showHits(q) {
      if (!hits) return;
      hits.innerHTML = "";
      matchingRows(q).forEach(function (row) {
        var b = document.createElement("button");
        b.type = "button";
        b.textContent = row.label;
        b.addEventListener("mousedown", function (ev) {
          ev.preventDefault();
          openFile(row.file);
        });
        hits.appendChild(b);
      });
    }

    if (search) {
      search.addEventListener("focus", function () {
        showHits(search.value.trim().toLowerCase());
      });
      search.addEventListener("input", function () {
        var typed = search.value.trim().toLowerCase();
        var exact = exactFile(search.value);
        if (exact) openFile(exact);
        else showHits(typed);
      });
      search.addEventListener("change", function () {
        openFile(exactFile(search.value) || bestFile(search.value));
      });
      search.addEventListener("keydown", function (ev) {
        if (ev.key === "Enter") {
          ev.preventDefault();
          openFile(exactFile(search.value) || bestFile(search.value));
        }
        if (ev.key === "Escape" && hits) hits.innerHTML = "";
      });
      document.addEventListener("mousedown", function (ev) {
        if (!hits || !hits.innerHTML) return;
        var t = ev.target;
        if (t === search || (hits.contains && hits.contains(t))) return;
        hits.innerHTML = "";
      });
    }

    var neu = document.getElementById("new-tutorial");
    if (neu) neu.addEventListener("click", function () {
      askForm("New tutorial", [
        { id: "title", label: "Title", value: "" },
        { id: "template", label: "Template", type: "select", options: [
          { id: "article", label: "Article" },
          { id: "reference", label: "Reference" }
        ] }
      ], "Create").then(function (fields) {
        if (!fields || !fields.title.trim()) return;
        var title = fields.title.trim();
        var template = fields.template === "reference" ? "reference" : "article";
        if (window.wiki && window.wiki.createTutorial) {
          var openMade = function (file) {
            sessionStorage.setItem("wiki-open-edit", file);
            location.hash = "#/" + encodeURIComponent(file);
            location.reload();
          };
          Promise.resolve(window.wiki.createTutorial(title, tutorialMarkdown(title, template))).catch(function () {
            return window.wiki.createTutorial(title);
          }).then(openMade).catch(function (err) {
            showError(escape(err && err.message ? err.message : String(err)));
          });
          return;
        }
        var slug = title.toLowerCase().replace(/[^a-z0-9]+/g, "-").replace(/^-|-$/g, "") || "tutorial";
        var file = "My Tutorials/" + slug + ".md";
        var md = tutorialMarkdown(title, template);
        var store = localStore();
        store[file] = {
          md: md,
          images: {},
          entries: [{ at: new Date().toISOString(), author: "You", note: "Created" }]
        };
        saveLocal(store);
        sessionStorage.setItem("wiki-open-edit", file);
        var next = "#/" + encodeURIComponent(file);
        if (location.hash === next) route();
        else location.hash = next;
      });
    });

    var imp = document.getElementById("import-tutorial");
    var fileInput = document.getElementById("import-file");
    if (imp && fileInput) {
      imp.addEventListener("click", function () { fileInput.click(); });
      fileInput.addEventListener("change", function () {
        var file = fileInput.files && fileInput.files[0];
        fileInput.value = "";
        if (!file) return;
        file.arrayBuffer().then(function (buf) { return unzip(new Uint8Array(buf)); }).then(function (entries) {
          var md = entries.filter(function (e) { return /\.md$/i.test(e.name); })[0];
          if (!md) throw new Error("That zip has no tutorial.");
          var text = new TextDecoder().decode(md.data);
          var title = "Imported tutorial";
          var m = text.match(/^title:\s*(.+)$/m);
          if (m) title = m[1].trim();
          var slug = title.toLowerCase().replace(/[^a-z0-9]+/g, "-").replace(/^-|-$/g, "") || "tutorial";
          var path = "My Tutorials/" + slug + ".md";
          var images = {};
          entries.forEach(function (e) {
            if (!/\.(png|jpg|jpeg|gif|webp)$/i.test(e.name)) return;
            var name = e.name.split("/").pop();
            var bin = "";
            for (var i = 0; i < e.data.length; i++) bin += String.fromCharCode(e.data[i]);
            var ext = (name.split(".").pop() || "png").toLowerCase();
            var mime = ext === "jpg" ? "jpeg" : ext;
            images[name] = "data:image/" + mime + ";base64," + btoa(bin);
          });
          var store = localStore();
          store[path] = { md: text, images: images };
          saveLocal(store);
          location.hash = "#/" + encodeURIComponent(path);
          route();
        }).catch(function (err) {
          showError(escape(err && err.message ? err.message : String(err)));
        });
      });
    }
  }

  function enhanceArticle() {
    var article = content.querySelector("article.article");
    if (!article) return;

    // 1. Build compact Quick-Jump pills for Step-by-Step Guide / Reference / More How-Tos / Troubleshooting
    var jumpBar = document.getElementById("jump-bar");
    if (jumpBar) {
      var jumps = [];
      var h2s = Array.prototype.slice.call(article.querySelectorAll(":scope > h2[id]"));
      var stepGuideRe = /^(?:part\s*\d+:\s*)?(?:step-by-step\s+guide|interactive\s+walkthrough)\b/i;
      var stepGuideCount = h2s.filter(function (h2) {
        return stepGuideRe.test((h2.textContent || "").trim());
      }).length;
      var hasStepGuide = stepGuideCount > 0;
      var hasTroubleshootH2 = false;
      h2s.forEach(function (h2) {
        var txt = (h2.textContent || "").trim();
        var label = txt;
        if (stepGuideRe.test(txt)) {
          label = stepGuideCount === 1 ? "1. Step-by-Step Guide" : txt.replace(/^Part\s*\d+:\s*/i, "");
        } else if (/^(?:part\s*\d+:\s*)?(?:complete\s+visual\s+reference|visual\s+reference|button\s*(?:&|and)?\s*control\s+reference|complete\s+reference)\b/i.test(txt)) {
          label = hasStepGuide ? "2. Button Reference" : "Button Reference";
        } else if (/^(?:part\s*\d+:\s*)?(?:more\s+how-to(?:\s+guides)?|additional\s+how-to(?:\s+guides)?)\b/i.test(txt)) {
          label = "More How-Tos";
        } else if (/^Part 1:\s*/i.test(txt)) {
          label = "1. Overview & Breakdown";
        } else if (/^Part 2:\s*/i.test(txt)) {
          label = "2. Step-by-Step How-Tos";
        }
        if (/^troubleshoot/i.test(txt)) hasTroubleshootH2 = true;
        jumps.push({ id: h2.id, label: label });
      });
      var firstFold = article.querySelector("details.fold");
      if (firstFold && !hasTroubleshootH2) {
        if (!firstFold.id) firstFold.id = "troubleshooting";
        var sumTxt = (firstFold.querySelector("summary") && firstFold.querySelector("summary").textContent) || "Troubleshooting";
        if (/troubleshoot|faq|limitation/i.test(sumTxt)) {
          jumps.push({ id: firstFold.id, label: "Troubleshooting", openFold: true });
        }
      }
      if (jumps.length >= 2) {
        jumpBar.innerHTML = jumps
          .map(function (j) {
            return '<a class="jump-pill" href="#' + encodeURIComponent(j.id) + '"' + (j.openFold ? ' data-open-fold="1"' : "") + ">" + escape(j.label) + "</a>";
          })
          .join("");
        jumpBar.removeAttribute("hidden");
        jumpBar.querySelectorAll("a.jump-pill").forEach(function (a) {
          a.addEventListener("click", function (ev) {
            ev.preventDefault();
            var targetId = decodeURIComponent((a.getAttribute("href") || "").slice(1));
            var el = document.getElementById(targetId);
            if (!el) return;
            if (a.getAttribute("data-open-fold") === "1" && el.tagName === "DETAILS") el.open = true;
            el.scrollIntoView({ behavior: "smooth", block: "start" });
          });
        });
      }
    }

    // 2. Wrap Part 2 "How Do I..." sections into crisp visual How-To cards
    var h3s = Array.prototype.slice.call(article.querySelectorAll(":scope > h3"));
    h3s.forEach(function (h3) {
      var txt = (h3.textContent || "").trim();
      if (!/^(How Do I|Where Should I|How to )/i.test(txt)) return;
      var card = document.createElement("section");
      card.className = "howto-card";
      h3.parentNode.insertBefore(card, h3);
      var node = h3;
      while (node) {
        var next = node.nextSibling;
        if (node !== h3 && node.nodeType === 1) {
          var tag = node.tagName;
          if (tag === "H2" || tag === "H3" || tag === "HR" || tag === "DETAILS" || node.classList.contains("howto-card")) {
            if (tag === "HR") node.remove();
            break;
          }
        }
        card.appendChild(node);
        node = next;
      }
    });

    // 3. Interactive Step-by-Step Story Players
    initStepPlayers(article);

    // 4. Tap-to-zoom lightbox on every guide screenshot, GIF, and WebP
    bindLightboxImages(article);
  }

  function bindLightboxImages(rootEl) {
    if (!rootEl) return;
    rootEl.querySelectorAll("figure.shot img, p > img, .step-slide img, .compare-pane img").forEach(function (img) {
      if (img.dataset.lightboxBound) return;
      img.dataset.lightboxBound = "1";
      img.classList.add("zoomable");
      img.addEventListener("click", function () {
        openLightbox(img.getAttribute("src") || "", img.getAttribute("alt") || "");
      });
    });
  }

  function initStepPlayers(rootEl) {
    if (!rootEl) return;
    rootEl.querySelectorAll(".step-player").forEach(function (player) {
      if (player.dataset.playerBound) return;
      player.dataset.playerBound = "1";
      var slides = Array.prototype.slice.call(player.querySelectorAll(":scope > .step-slides > .step-slide"));
      if (!slides.length) return;
      var dots = Array.prototype.slice.call(player.querySelectorAll(":scope > .step-topbar .step-dot"));
      var counter = player.querySelector(":scope > .step-topbar .step-counter");
      var modeBtn = player.querySelector(":scope > .step-topbar .step-mode-btn");
      var fill = player.querySelector(":scope > .step-progress-bar .step-progress-fill");
      var prevBtn = player.querySelector(":scope > .step-controls .step-prev");
      var nextBtn = player.querySelector(":scope > .step-controls .step-next");
      var statusEl = player.querySelector(":scope > .step-controls .step-controls-status");
      var slidesWrap = player.querySelector(":scope > .step-slides");
      var total = slides.length;
      var index = 0;

      function eagerSlideImages(idx) {
        if (idx < 0 || idx >= total) return;
        slides[idx].querySelectorAll("img").forEach(function (img) {
          img.loading = "eager";
        });
      }

      function renderState(scrollToTop) {
        player.setAttribute("data-index", String(index));
        slides.forEach(function (slide, si) {
          slide.classList.toggle("is-active", si === index);
        });
        dots.forEach(function (dot, di) {
          dot.classList.toggle("is-active", di === index);
          dot.classList.toggle("is-done", di < index);
          dot.setAttribute("aria-selected", di === index ? "true" : "false");
        });
        if (counter) {
          counter.innerHTML = "Step <strong>" + (index + 1) + "</strong> of <strong>" + total + "</strong>";
        }
        if (fill) {
          fill.style.width = Math.round(((index + 1) / total) * 100) + "%";
        }
        if (prevBtn) prevBtn.disabled = index <= 0;
        if (nextBtn) nextBtn.disabled = index >= total - 1;
        if (statusEl) statusEl.textContent = (index + 1) + " / " + total;
        eagerSlideImages(index);
        eagerSlideImages(index + 1);
        if (scrollToTop && player.getAttribute("data-mode") !== "all") {
          var rect = player.getBoundingClientRect();
          if (rect.top < 64) {
            player.scrollIntoView({ behavior: "smooth", block: "start" });
          }
        }
      }

      function goTo(nextIdx, scrollToTop) {
        var clamped = Math.max(0, Math.min(total - 1, nextIdx));
        if (clamped === index && player.getAttribute("data-mode") !== "all") return;
        index = clamped;
        renderState(scrollToTop);
        if (player.getAttribute("data-mode") === "all" && slides[index]) {
          slides[index].scrollIntoView({ behavior: "smooth", block: "start" });
        }
      }

      function setMode(mode) {
        var isAll = mode === "all";
        player.setAttribute("data-mode", isAll ? "all" : "slide");
        if (modeBtn) {
          modeBtn.textContent = isAll ? "Slide Mode" : "View All Steps";
          modeBtn.setAttribute("aria-pressed", isAll ? "true" : "false");
        }
        if (isAll) {
          for (var s = 0; s < total; s++) eagerSlideImages(s);
        }
      }

      dots.forEach(function (dot) {
        dot.addEventListener("click", function () {
          var target = parseInt(dot.getAttribute("data-step"), 10);
          if (!isNaN(target)) goTo(target, false);
        });
      });

      if (prevBtn) {
        prevBtn.addEventListener("click", function () {
          goTo(index - 1, true);
        });
      }
      if (nextBtn) {
        nextBtn.addEventListener("click", function () {
          goTo(index + 1, true);
        });
      }
      if (modeBtn) {
        modeBtn.addEventListener("click", function () {
          var cur = player.getAttribute("data-mode") || "slide";
          setMode(cur === "all" ? "slide" : "all");
        });
      }

      player.addEventListener("keydown", function (ev) {
        if (player.getAttribute("data-mode") === "all") return;
        if (ev.altKey || ev.ctrlKey || ev.metaKey) return;
        var tag = ev.target && ev.target.tagName;
        if (tag === "INPUT" || tag === "TEXTAREA" || tag === "SELECT") return;
        if (ev.key === "ArrowRight") {
          ev.preventDefault();
          goTo(index + 1, true);
        } else if (ev.key === "ArrowLeft") {
          ev.preventDefault();
          goTo(index - 1, true);
        } else if (ev.key === "Home") {
          ev.preventDefault();
          goTo(0, true);
        } else if (ev.key === "End") {
          ev.preventDefault();
          goTo(total - 1, true);
        }
      });

      if (slidesWrap) {
        var touchStartX = 0;
        var touchStartY = 0;
        var touchStartTime = 0;
        var trackingTouch = false;
        slidesWrap.addEventListener("touchstart", function (ev) {
          if (player.getAttribute("data-mode") === "all") return;
          if (!ev.touches || ev.touches.length !== 1) {
            trackingTouch = false;
            return;
          }
          if (ev.target && ev.target.closest && ev.target.closest("pre, .table-wrap")) {
            trackingTouch = false;
            return;
          }
          touchStartX = ev.touches[0].clientX;
          touchStartY = ev.touches[0].clientY;
          touchStartTime = Date.now();
          trackingTouch = true;
        }, { passive: true });
        slidesWrap.addEventListener("touchend", function (ev) {
          if (!trackingTouch) return;
          trackingTouch = false;
          if (player.getAttribute("data-mode") === "all") return;
          if (!ev.changedTouches || !ev.changedTouches.length) return;
          var dx = ev.changedTouches[0].clientX - touchStartX;
          var dy = ev.changedTouches[0].clientY - touchStartY;
          var dt = Date.now() - touchStartTime;
          if (dt < 800 && Math.abs(dx) >= 48 && Math.abs(dx) > Math.abs(dy) * 1.35) {
            if (dx < 0) goTo(index + 1, true);
            else goTo(index - 1, true);
          }
        }, { passive: true });
      }

      renderState(false);
    });
  }

  function openLightbox(src, alt) {
    if (!src) return;
    var existing = document.querySelector(".img-lightbox");
    if (existing) existing.remove();
    var overlay = document.createElement("div");
    overlay.className = "img-lightbox";
    overlay.setAttribute("role", "dialog");
    overlay.setAttribute("aria-modal", "true");
    overlay.innerHTML =
      '<button type="button" class="lightbox-close" aria-label="Close image">✕ Close</button>' +
      '<div class="lightbox-inner"><img src="' + escape(src) + '" alt="' + escape(alt) + '">' +
      (alt ? '<p class="lightbox-cap">' + escape(alt) + "</p>" : "") +
      "</div>";
    function close() {
      overlay.remove();
      document.removeEventListener("keydown", onKey);
    }
    function onKey(ev) { if (ev.key === "Escape") close(); }
    overlay.addEventListener("click", function (ev) {
      if (ev.target === overlay || ev.target.classList.contains("lightbox-close")) close();
    });
    document.addEventListener("keydown", onKey);
    document.body.appendChild(overlay);
  }

  var btn = document.getElementById("nav-toggle");
  var side = document.querySelector(".sidebar");
  var backdrop = document.getElementById("nav-backdrop");
  function setMobileNav(open) {
    if (!side) return;
    side.classList.toggle("open", open);
    if (backdrop) {
      if (open) backdrop.removeAttribute("hidden");
      else backdrop.setAttribute("hidden", "");
    }
    if (btn) btn.setAttribute("aria-expanded", open ? "true" : "false");
  }
  if (btn && side) {
    btn.addEventListener("click", function () {
      setMobileNav(!side.classList.contains("open"));
    });
    if (backdrop) backdrop.addEventListener("click", function () { setMobileNav(false); });
    side.addEventListener("click", function (ev) {
      if (ev.target && ev.target.closest && ev.target.closest("a")) setMobileNav(false);
    });
    document.addEventListener("keydown", function (ev) {
      if (ev.key === "Escape" && side.classList.contains("open")) setMobileNav(false);
    });
  }

  (function bindSiteTools() {
    var root = document.documentElement;
    var themeBtn = document.getElementById("theme-toggle");
    var a11yBtn = document.getElementById("a11y-toggle");
    var panel = document.getElementById("a11y-panel");
    var contrast = document.getElementById("a11y-contrast");
    var dyslexic = document.getElementById("a11y-dyslexic");
    function paintTheme() {
      var dark = root.getAttribute("data-theme") === "dark";
      if (themeBtn) {
        themeBtn.textContent = dark ? "Light" : "Dark";
        themeBtn.setAttribute("aria-pressed", dark ? "true" : "false");
      }
    }
    paintTheme();
    var creditsBtn = document.getElementById("credits-link");
    if (creditsBtn) creditsBtn.addEventListener("click", function () {
      location.href = pageHref("Start Here/credits.md");
    });
    var holidayBtn = document.getElementById("holiday-cycle");
    if (holidayBtn && navigator.userAgent.indexOf("Electron") !== -1 && window.wikiHolidayList) {
      function paintHoliday() {
        var h = window.wikiHoliday(new Date());
        window.wikiHolidayList.forEach(function (item) { root.classList.remove(item.id); });
        if (h) root.classList.add("holiday", h.id);
        else root.classList.remove("holiday");
        var mark = h ? '<span class="holiday-mark" aria-hidden="true">' + h.mark + "</span>" : "";
        holidayBtn.innerHTML = window.wikiHolidayPick ? mark + " " + escape(h.name) : (h ? "Auto " + mark : "Auto");
      }
      holidayBtn.removeAttribute("hidden");
      paintHoliday();
      holidayBtn.addEventListener("click", function () {
        var list = window.wikiHolidayList;
        var idx = -1;
        if (window.wikiHolidayPick) {
          for (var i = 0; i < list.length; i++) if (list[i].id === window.wikiHolidayPick) idx = i;
        }
        idx += 1;
        window.wikiHolidayPick = idx >= list.length ? null : list[idx].id;
        paintHoliday();
        route();
      });
    }
    if (themeBtn) themeBtn.addEventListener("click", function () {
      if (contrast) contrast.checked = false;
      localStorage.removeItem("wiki-contrast");
      var next = root.getAttribute("data-theme") === "dark" ? "light" : "dark";
      root.setAttribute("data-theme", next);
      localStorage.setItem("wiki-theme", next);
      paintTheme();
    });
    function setPanel(open) {
      if (!panel || !a11yBtn) return;
      if (open) panel.removeAttribute("hidden");
      else panel.setAttribute("hidden", "");
      a11yBtn.setAttribute("aria-expanded", open ? "true" : "false");
    }
    if (a11yBtn && panel) a11yBtn.addEventListener("click", function (ev) {
      ev.stopPropagation();
      setPanel(panel.hasAttribute("hidden"));
    });
    document.addEventListener("click", function (ev) {
      if (!panel || panel.hasAttribute("hidden")) return;
      if (panel.contains(ev.target) || ev.target === a11yBtn) return;
      setPanel(false);
    });
    document.addEventListener("keydown", function (ev) {
      if (ev.key === "Escape") setPanel(false);
    });
    if (contrast) {
      contrast.checked = root.getAttribute("data-theme") === "contrast";
      contrast.addEventListener("change", function () {
        if (contrast.checked) {
          root.setAttribute("data-theme", "contrast");
          localStorage.setItem("wiki-contrast", "1");
        } else {
          localStorage.removeItem("wiki-contrast");
          root.setAttribute("data-theme", localStorage.getItem("wiki-theme") || "light");
        }
        paintTheme();
      });
    }
    if (dyslexic) {
      dyslexic.checked = root.classList.contains("dyslexic");
      dyslexic.addEventListener("change", function () {
        root.classList.toggle("dyslexic", dyslexic.checked);
        localStorage.setItem("wiki-dyslexic", dyslexic.checked ? "1" : "");
      });
    }
    document.querySelectorAll(".a11y-sizes button").forEach(function (b) {
      b.addEventListener("click", function () {
        var size = b.getAttribute("data-font") || "16";
        root.style.fontSize = size + "px";
        localStorage.setItem("wiki-font", size);
      });
    });
  })();

  (function bindDevUnlock() {
    var logo = document.querySelector(".brand-logo");
    if (!logo) return;
    var over = false;
    logo.addEventListener("mouseenter", function () { over = true; });
    logo.addEventListener("mouseleave", function () { over = false; });
    document.addEventListener("keydown", function (ev) {
      if (!over || (ev.key !== "f" && ev.key !== "F")) return;
      var tag = ev.target && ev.target.tagName;
      if (tag === "INPUT" || tag === "TEXTAREA") return;
      if (localStorage.getItem("wiki-dev") === "1") return;
      ev.preventDefault();
      localStorage.setItem("wiki-dev", "1");
      var note = document.createElement("div");
      note.className = "dev-toast";
      note.setAttribute("role", "status");
      note.textContent = "The Dev Wiki got unlocked.";
      document.body.appendChild(note);
      setTimeout(function () { note.remove(); }, 4000);
      route();
    });
  })();

  (function initPwa() {
    if (location.protocol === "file:") return;

    var isStandalone =
      (window.matchMedia && window.matchMedia("(display-mode: standalone)").matches) ||
      window.navigator.standalone === true;

    var deferredPrompt = null;
    var sidebarWrap = null;
    var installBar = null;
    var iosTip = null;

    function removeInstallUi() {
      if (sidebarWrap) { sidebarWrap.remove(); sidebarWrap = null; }
      if (installBar) { installBar.remove(); installBar = null; }
      if (iosTip) { iosTip.remove(); iosTip = null; }
    }

    function triggerInstall() {
      if (!deferredPrompt) return;
      var promptEvt = deferredPrompt;
      deferredPrompt = null;
      promptEvt.prompt();
      if (promptEvt.userChoice && promptEvt.userChoice.then) {
        promptEvt.userChoice.then(function (res) {
          if (res && res.outcome === "accepted") {
            removeInstallUi();
          }
        }).catch(function () {});
      }
    }

    function showInstallUi() {
      if (isStandalone || !deferredPrompt) return;
      // 1. Sidebar Install App button (above New tutorial / Import tutorial)
      var actions = document.querySelector(".sidebar .wiki-actions");
      if (actions && !sidebarWrap) {
        sidebarWrap = document.createElement("div");
        sidebarWrap.className = "pwa-sidebar-install";
        sidebarWrap.innerHTML =
          '<button type="button" class="pwa-install-btn">📲 Install App</button>';
        sidebarWrap.querySelector(".pwa-install-btn").addEventListener("click", triggerInstall);
        actions.parentNode.insertBefore(sidebarWrap, actions);
      }
      // 2. Dismissible bottom install pill (never crowds mobile .topbar)
      var dismissed = false;
      try { dismissed = localStorage.getItem("wiki-pwa-dismissed") === "1"; } catch (e) {}
      if (!dismissed && !installBar) {
        installBar = document.createElement("div");
        installBar.className = "pwa-install-bar";
        installBar.setAttribute("role", "region");
        installBar.setAttribute("aria-label", "Install Wiki App");
        installBar.innerHTML =
          '<img class="pwa-bar-icon" src="icon-192.png" alt="" width="28" height="28">' +
          '<div class="pwa-bar-text"><strong>Install SSF2M Wiki</strong><span>Offline guides &amp; fullscreen reading</span></div>' +
          '<button type="button" class="pwa-bar-cta">📲 Install App</button>' +
          '<button type="button" class="pwa-bar-close" aria-label="Dismiss install banner">&times;</button>';
        installBar.querySelector(".pwa-bar-cta").addEventListener("click", triggerInstall);
        installBar.querySelector(".pwa-bar-close").addEventListener("click", function () {
          try { localStorage.setItem("wiki-pwa-dismissed", "1"); } catch (e) {}
          if (installBar) { installBar.remove(); installBar = null; }
        });
        document.body.appendChild(installBar);
      }
    }

    if (!isStandalone) {
      window.addEventListener("beforeinstallprompt", function (ev) {
        ev.preventDefault();
        deferredPrompt = ev;
        showInstallUi();
      });
      window.addEventListener("appinstalled", function () {
        deferredPrompt = null;
        removeInstallUi();
      });

      // iOS Safari Add-to-Home-Screen tip (when not standalone and not dismissed)
      var ua = navigator.userAgent || "";
      var isIos = /iPad|iPhone|iPod/.test(ua) || (navigator.platform === "MacIntel" && navigator.maxTouchPoints > 1);
      var isSafari = /Safari/i.test(ua) && !/CriOS|FxiOS|EdgiOS|OPiOS/i.test(ua);
      var iosDismissed = false;
      try { iosDismissed = localStorage.getItem("wiki-ios-tip-dismissed") === "1"; } catch (e) {}
      if (isIos && isSafari && !iosDismissed) {
        iosTip = document.createElement("div");
        iosTip.className = "pwa-ios-tip";
        iosTip.setAttribute("role", "status");
        iosTip.innerHTML =
          '<span>📲 <strong>Install as App:</strong> Tap <strong>Share</strong> &rarr; <strong>Add to Home Screen</strong></span>' +
          '<button type="button" class="pwa-bar-close" aria-label="Dismiss install tip">&times;</button>';
        iosTip.querySelector(".pwa-bar-close").addEventListener("click", function () {
          try { localStorage.setItem("wiki-ios-tip-dismissed", "1"); } catch (e) {}
          if (iosTip) { iosTip.remove(); iosTip = null; }
        });
        document.body.appendChild(iosTip);
      }
    }

    if (!("serviceWorker" in navigator)) return;

    var updateToast = null;
    var refreshing = false;

    function showUpdateToast(waitingWorker) {
      if (!waitingWorker || updateToast) return;
      updateToast = document.createElement("button");
      updateToast.type = "button";
      updateToast.className = "pwa-update-toast";
      updateToast.setAttribute("role", "status");
      updateToast.textContent = "✨ Wiki updated — tap to refresh";
      updateToast.addEventListener("click", function () {
        updateToast.disabled = true;
        updateToast.textContent = "Updating…";
        waitingWorker.postMessage({ type: "SKIP_WAITING" });
      });
      document.body.appendChild(updateToast);
    }

    navigator.serviceWorker.addEventListener("controllerchange", function () {
      if (refreshing) return;
      refreshing = true;
      location.reload();
    });

    navigator.serviceWorker.register("./sw.js").then(function (reg) {
      if (reg.waiting && navigator.serviceWorker.controller) {
        showUpdateToast(reg.waiting);
      }
      reg.addEventListener("updatefound", function () {
        var next = reg.installing;
        if (!next) return;
        next.addEventListener("statechange", function () {
          if (next.state === "installed" && navigator.serviceWorker.controller) {
            showUpdateToast(next);
          }
        });
      });
    }).catch(function () { /* ignore SW registration failures on restricted contexts */ });
  })();

  mountCorner();
  if (nav) nav.addEventListener("pointerdown", saveNavScroll, true);
  window.addEventListener("hashchange", route);
  route();
})();
