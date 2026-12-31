/* Markdown -> HTML for SSF2 Mod Manager Wiki (local, zero dependencies). */
(function (global) {
  function escapeHtml(s) {
    return String(s)
      .replace(/&/g, "&amp;")
      .replace(/</g, "&lt;")
      .replace(/>/g, "&gt;")
      .replace(/"/g, "&quot;");
  }

  function rewriteHref(href) {
    if (!href || /^(https?:|mailto:|ssf2mm:|#)/i.test(href)) return href;
    if (/\.md(?:#.*)?$/i.test(href)) {
      return "#md-rel:" + encodeURIComponent(href.replace(/\\/g, "/"));
    }
    return href;
  }

  function inline(text) {
    var codes = [];
    var s = escapeHtml(text);
    // Preserve backtick code spans before running emphasis/link/br transforms.
    s = s.replace(/`([^`]+)`/g, function (_, c) {
      codes.push("<code>" + c + "</code>");
      return "\x00CODE" + (codes.length - 1) + "\x00";
    });
    // Allow explicit <br> / <br/> breaks and unescape \| cleanly inside cells & text.
    s = s.replace(/&lt;br\s*\/?&gt;/gi, "<br>");
    s = s.replace(/\\\|/g, "|");
    // Links
    s = s.replace(/\[([^\]]+)\]\(([^)]+)\)/g, function (_, label, href) {
      var target = rewriteHref(href);
      var cls = /^ssf2mm:/i.test(target) ? ' class="open-mm-btn"' : "";
      var ext = /^https?:/i.test(target) ? ' target="_blank" rel="noopener"' : "";
      return '<a' + cls + ' href="' + target + '"' + ext + ">" + label + "</a>";
    });
    // Bold, italic, strikethrough
    s = s.replace(/\*\*([^*]+)\*\*/g, "<strong>$1</strong>");
    s = s.replace(/\*([^*\n]+)\*/g, "<em>$1</em>");
    s = s.replace(/~~([^~]+)~~/g, "<del>$1</del>");
    // Restore code spans
    s = s.replace(/\x00CODE(\d+)\x00/g, function (_, i) {
      return codes[Number(i)] || "";
    });
    return s;
  }

  function stripMd(text) {
    return String(text || "")
      .replace(/`([^`]+)`/g, "$1")
      .replace(/\*\*([^*]+)\*\*/g, "$1")
      .replace(/\*([^*]+)\*/g, "$1")
      .replace(/\[([^\]]+)\]\([^)]+\)/g, "$1")
      .replace(/<br\s*\/?>/gi, " ")
      .trim();
  }

  function slug(text) {
    var s = stripMd(text)
      .toLowerCase()
      .replace(/[^a-z0-9]+/g, "-")
      .replace(/^-|-$/g, "");
    return s || "section";
  }

  // Split a Markdown table row on unescaped `|`, converting `\|` back to `|`.
  function splitTableRow(line) {
    var trimmed = line.trim();
    if (trimmed.charAt(0) === "|") trimmed = trimmed.slice(1);
    if (trimmed.length && trimmed.charAt(trimmed.length - 1) === "|" && trimmed.charAt(trimmed.length - 2) !== "\\") {
      trimmed = trimmed.slice(0, -1);
    }
    var cells = [];
    var cur = "";
    for (var idx = 0; idx < trimmed.length; idx++) {
      var ch = trimmed.charAt(idx);
      if (ch === "\\" && idx + 1 < trimmed.length && trimmed.charAt(idx + 1) === "|") {
        cur += "|";
        idx++;
      } else if (ch === "|") {
        cells.push(cur.trim());
        cur = "";
      } else {
        cur += ch;
      }
    }
    cells.push(cur.trim());
    return cells;
  }

  // Identify UI-breakdown / reference tables that read dramatically better as
  // mobile-friendly visual callout cards instead of cramped multi-column tables.
  function isCalloutBreakdownTable(header, tableClass) {
    if (tableClass === "infobox") return false;
    if (header.length < 2 || header.length > 3) return false;
    var h0 = stripMd(header[0]).toLowerCase();
    var hLast = stripMd(header[header.length - 1]).toLowerCase();
    var firstKeys = [
      "callout", "#", "control", "button", "field", "option", "section",
      "tab", "tool", "setting", "tile", "area", "action", "callout / control",
      "field / control", "option / control", "section / control", "section / button",
      "toggle", "row", "column", "movement style", "crusade element", "mugen component",
      "file / folder", "where you are", "method", "mode"
    ];
    if (firstKeys.indexOf(h0) >= 0) return true;
    if (/callout|control|button|setting|tool|tab|option/.test(h0) && /what it|purpose|does|opens|how|behave/.test(hLast)) {
      return true;
    }
    return false;
  }

  function renderCalloutCards(header, rows) {
    var out = ['<div class="callout-list">'];
    rows.forEach(function (cells) {
      var c0 = cells[0] || "";
      var c1 = cells[1] || "";
      var c2 = cells[2] || "";
      var hasBadgeCol = header.length === 3 && /^(callout|#|column|row)$/i.test(stripMd(header[0]));
      out.push('<div class="callout-card">');
      if (header.length === 2) {
        out.push('<div class="callout-head">' + inline(c0) + "</div>");
        out.push('<div class="callout-body">' + inline(c1) + "</div>");
      } else if (hasBadgeCol) {
        out.push(
          '<div class="callout-head"><span class="callout-badge">' +
            inline(c0) +
            '</span><span class="callout-title">' +
            inline(c1) +
            "</span></div>"
        );
        out.push('<div class="callout-body">' + inline(c2) + "</div>");
      } else {
        // 3-column with middle tag (e.g. Toggle | Default | What It Does, or File | Purpose | How)
        var midLabel = stripMd(header[1]);
        out.push(
          '<div class="callout-head"><span class="callout-title">' +
            inline(c0) +
            '</span>' +
            (c1 ? '<span class="callout-meta">' + (midLabel ? escapeHtml(midLabel) + ": " : "") + inline(c1) + "</span>" : "") +
            "</div>"
        );
        out.push('<div class="callout-body">' + inline(c2) + "</div>");
      }
      out.push("</div>");
    });
    out.push("</div>");
    return out.join("\n");
  }

  function renderMarkdown(md) {
    var lines = md.replace(/\r\n/g, "\n").split("\n");
    var html = [];
    var i = 0;
    var listStack = []; // [{ type: "ul"|"ol", indent: number }]
    var inCode = false;
    var codeBuf = [];
    var pendingTable = "";
    var pendingList = "";
    var usedIds = {};

    function headingId(text) {
      var base = slug(text);
      var id = base;
      var n = 2;
      while (usedIds[id]) {
        id = base + "-" + n;
        n++;
      }
      usedIds[id] = true;
      pendingTable = id === "info" ? "infobox" : "";
      pendingList = id === "contents" ? "toc" : "";
      return id;
    }

    function dropPending() {
      pendingTable = "";
      pendingList = "";
    }

    function closeAllLists() {
      while (listStack.length) {
        var top = listStack.pop();
        html.push("</li></" + top.type + ">");
      }
    }

    function pushListItem(type, indent, contentHtml) {
      // Unwind deeper lists
      while (listStack.length && indent < listStack[listStack.length - 1].indent) {
        var closed = listStack.pop();
        html.push("</li></" + closed.type + ">");
      }
      // Switch type at same indent if ul <-> ol
      if (listStack.length && indent === listStack[listStack.length - 1].indent && listStack[listStack.length - 1].type !== type) {
        var swapped = listStack.pop();
        html.push("</li></" + swapped.type + ">");
      }
      if (!listStack.length || indent > listStack[listStack.length - 1].indent) {
        var listClass = "";
        if (!listStack.length && type === "ol" && pendingList) {
          listClass = pendingList;
        }
        dropPending();
        html.push("<" + type + (listClass ? ' class="' + listClass + '"' : "") + "><li>" + contentHtml);
        listStack.push({ type: type, indent: indent });
      } else {
        html.push("</li><li>" + contentHtml);
      }
    }

    while (i < lines.length) {
      var line = lines[i];

      if (inCode) {
        if (/^```/.test(line)) {
          html.push("<pre><code>" + escapeHtml(codeBuf.join("\n")) + "</code></pre>");
          codeBuf = [];
          inCode = false;
          i++;
          continue;
        }
        codeBuf.push(line);
        i++;
        continue;
      }

      var fence = line.match(/^```([\w-]*)\s*$/);
      if (fence) {
        closeAllLists();
        dropPending();
        inCode = true;
        i++;
        continue;
      }

      if (/^\s*$/.test(line)) {
        // Keep open list if the next non-blank line is an indented continuation or list item
        var peek = i + 1;
        while (peek < lines.length && /^\s*$/.test(lines[peek])) peek++;
        var nextLine = peek < lines.length ? lines[peek] : "";
        var staysInList = listStack.length > 0 && (
          /^\s+!\[[^\]]*\]\([^)]+\)\s*$/.test(nextLine) ||
          /^(\s*)(?:[-*]|\d+\.)\s+/.test(nextLine)
        );
        if (!staysInList) closeAllLists();
        i++;
        continue;
      }

      // Horizontal rule: ---, ***, ___
      if (/^(?:---+|\*\*\*+|___+)\s*$/.test(line.trim())) {
        closeAllLists();
        dropPending();
        html.push('<hr class="md-hr">');
        i++;
        continue;
      }

      // Blockquote (supports multi-line paragraphs & nested bullets cleanly)
      if (/^>\s?/.test(line)) {
        closeAllLists();
        dropPending();
        var bqLines = [];
        while (i < lines.length && /^>\s?/.test(lines[i])) {
          bqLines.push(lines[i].replace(/^>\s?/, ""));
          i++;
        }
        var bqBody = bqLines.join("\n");
        var isSimple = bqLines.length === 1 && !/^[-*]\s+/.test(bqLines[0]);
        html.push(
          '<div class="tip">' +
            (isSimple ? inline(bqLines[0]) : renderMarkdown(bqBody)) +
            "</div>"
        );
        continue;
      }

      // Collapsible details block
      var details = line.match(/^:::details(?:\s+(.+))?\s*$/);
      if (details) {
        closeAllLists();
        dropPending();
        var summary = details[1] || "Details";
        var buf = [];
        i++;
        while (i < lines.length && !/^:::\s*$/.test(lines[i])) {
          buf.push(lines[i]);
          i++;
        }
        if (i < lines.length) i++;
        html.push(
          '<details class="fold"><summary>' +
            inline(summary) +
            "</summary>" +
            renderMarkdown(buf.join("\n")) +
            "</details>"
        );
        continue;
      }

      // Headings h1 - h6
      var hm = line.match(/^(#{1,6})\s+(.+)$/);
      if (hm) {
        closeAllLists();
        var level = hm[1].length;
        var hid = headingId(hm[2]);
        html.push("<h" + level + ' id="' + hid + '">' + inline(hm[2]) + "</h" + level + ">");
        i++;
        continue;
      }

      // Markdown tables
      if (/^\|/.test(line) && i + 1 < lines.length && /^\|?[\s:\-|]+$/.test(lines[i + 1]) && /-/.test(lines[i + 1])) {
        closeAllLists();
        var header = splitTableRow(line);
        i += 2;
        var rows = [];
        while (i < lines.length && /^\|/.test(lines[i])) {
          rows.push(splitTableRow(lines[i]));
          i++;
        }
        var tableClass = pendingTable;
        dropPending();
        if (isCalloutBreakdownTable(header, tableClass)) {
          html.push(renderCalloutCards(header, rows));
        } else {
          var editHalf = header.some(function (c) { return c.indexOf("Edit from the official SWF") >= 0; });
          var classes = ["responsive-table"];
          if (editHalf) classes.push("edit-half");
          if (tableClass) classes.push(tableClass);
          html.push('<div class="table-wrap"><table class="' + classes.join(" ") + '"><thead><tr>');
          header.forEach(function (c) {
            var span = tableClass === "infobox" && header.length === 1 ? ' colspan="2"' : "";
            html.push("<th" + span + ">" + inline(c) + "</th>");
          });
          html.push("</tr></thead><tbody>");
          rows.forEach(function (cells) {
            html.push("<tr>");
            cells.forEach(function (c, ci) {
              var lbl = header[ci] ? stripMd(header[ci]) : "";
              html.push('<td data-label="' + escapeHtml(lbl) + '">' + inline(c) + "</td>");
            });
            html.push("</tr>");
          });
          html.push("</tbody></table></div>");
        }
        continue;
      }

      // Standalone image line (including indented inside a numbered step)
      var imgLine = line.match(/^(\s*)!\[([^\]]*)\]\(([^)]+)\)\s*$/);
      if (imgLine) {
        var imgIndent = imgLine[1].length;
        var alt = imgLine[2].trim() || "Screenshot";
        var imgSrc = imgLine[3].trim();
        var figHtml = "";
        if (!/^[a-z]+:/i.test(imgSrc)) {
          figHtml =
            '<figure class="shot"><img alt="' +
            escapeHtml(alt) +
            '" data-rel="' +
            escapeHtml(imgSrc) +
            '" loading="lazy"><span class="shot-zoom-hint" aria-hidden="true">Tap to zoom</span></figure>';
        }
        if (listStack.length > 0 && imgIndent > 0) {
          if (figHtml) html.push(figHtml);
        } else {
          closeAllLists();
          dropPending();
          if (figHtml) html.push(figHtml);
        }
        i++;
        continue;
      }

      // Unordered list item (supports nested indentation)
      var ul = line.match(/^(\s*)[-*]\s+(.+)$/);
      if (ul) {
        pushListItem("ul", ul[1].length, inline(ul[2]));
        i++;
        continue;
      }

      // Ordered list item (supports nested indentation)
      var ol = line.match(/^(\s*)\d+\.\s+(.+)$/);
      if (ol) {
        pushListItem("ol", ol[1].length, inline(ol[2]));
        i++;
        continue;
      }

      closeAllLists();
      dropPending();
      html.push("<p>" + inline(line) + "</p>");
      i++;
    }

    closeAllLists();
    if (inCode) {
      html.push("<pre><code>" + escapeHtml(codeBuf.join("\n")) + "</code></pre>");
    }
    return html.join("\n");
  }

  function parseFrontMatter(raw) {
    var m = raw.match(/^---\r?\n([\s\S]*?)\r?\n---\r?\n([\s\S]*)$/);
    if (!m) return { meta: {}, body: raw };
    var meta = {};
    m[1].split(/\r?\n/).forEach(function (line) {
      var kv = line.match(/^(\w+)\s*:\s*(.*)$/);
      if (!kv) return;
      var key = kv[1];
      var val = kv[2].trim().replace(/^["']|["']$/g, "");
      if (key === "order") meta.order = parseInt(val, 10) || 100;
      else meta[key] = val;
    });
    return { meta: meta, body: m[2] };
  }

  global.Ssf2DocsMd = { renderMarkdown: renderMarkdown, parseFrontMatter: parseFrontMatter };
})(window);
