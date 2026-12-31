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

  // CommonMark multi-backtick code span scanner (handles `a`, `` ` ``, ``a `b` c``, etc.)
  function replaceCodeSpans(str, fn) {
    var out = "";
    var i = 0;
    var len = str.length;
    while (i < len) {
      if (str.charAt(i) !== "`") {
        out += str.charAt(i);
        i++;
        continue;
      }
      var ticks = 0;
      while (i + ticks < len && str.charAt(i + ticks) === "`") ticks++;
      var j = i + ticks;
      var closeAt = -1;
      while (j < len) {
        if (str.charAt(j) === "`") {
          var run = 0;
          while (j + run < len && str.charAt(j + run) === "`") run++;
          if (run === ticks) {
            closeAt = j;
            break;
          }
          j += run;
        } else {
          j++;
        }
      }
      if (closeAt >= 0) {
        var inner = str.slice(i + ticks, closeAt);
        if (inner.length >= 2 && inner.charAt(0) === " " && inner.charAt(inner.length - 1) === " " && /[^ ]/.test(inner)) {
          inner = inner.slice(1, -1);
        }
        out += fn(inner);
        i = closeAt + ticks;
      } else {
        out += str.slice(i, i + ticks);
        i += ticks;
      }
    }
    return out;
  }

  // CommonMark-style delimiter-stack emphasis for *, **, *** (supports nested bold + italic like **... *(note)***)
  function renderEmphasis(str) {
    if (str.indexOf("*") < 0) return str;
    var tokens = [];
    var delims = [];
    var i = 0;
    var len = str.length;
    var isWs = function (ch) { return !ch || /\s/.test(ch); };
    var isPunct = function (ch) {
      return !!ch && /[!"#$%&'()*+,\-./:;<=>?@[\\\]^_`{|}~\u2013\u2014\u2018\u2019\u201C\u201D]/.test(ch);
    };
    var prevChar = function () {
      if (!tokens.length) return "";
      var t = tokens[tokens.length - 1];
      if (t.type === "opaque") return "A";
      return t.val.charAt(t.val.length - 1);
    };
    var peekChar = function (pos) {
      if (pos >= len) return "";
      if (str.charAt(pos) === "<" || str.charAt(pos) === "\x00") return "A";
      return str.charAt(pos);
    };
    while (i < len) {
      var ch = str.charAt(i);
      if (ch === "<") {
        var gt = str.indexOf(">", i + 1);
        if (gt > i) {
          tokens.push({ type: "opaque", val: str.slice(i, gt + 1) });
          i = gt + 1;
          continue;
        }
      }
      if (ch === "\x00") {
        var endNull = str.indexOf("\x00", i + 1);
        if (endNull > i) {
          tokens.push({ type: "opaque", val: str.slice(i, endNull + 1) });
          i = endNull + 1;
          continue;
        }
      }
      if (ch === "*") {
        var run = 0;
        while (i + run < len && str.charAt(i + run) === "*") run++;
        var before = prevChar();
        var after = peekChar(i + run);
        var bWs = isWs(before), aWs = isWs(after);
        var bPunct = isPunct(before), aPunct = isPunct(after);
        var leftFlanking = !aWs && (!aPunct || bWs || bPunct);
        var rightFlanking = !bWs && (!bPunct || aWs || aPunct);
        var tokIdx = tokens.length;
        tokens.push({ type: "delim", val: str.slice(i, i + run) });
        delims.push({
          tokIdx: tokIdx,
          rem: run,
          orig: run,
          canOpen: leftFlanking,
          canClose: rightFlanking,
          openTags: [],
          closeTags: []
        });
        i += run;
        continue;
      }
      var start = i;
      i++;
      while (i < len) {
        var c = str.charAt(i);
        if (c === "*" || c === "<" || c === "\x00") break;
        i++;
      }
      tokens.push({ type: "text", val: str.slice(start, i) });
    }
    for (var ci = 0; ci < delims.length; ci++) {
      var closer = delims[ci];
      while (closer.canClose && closer.rem > 0) {
        var matched = -1;
        for (var oi = ci - 1; oi >= 0; oi--) {
          var opener = delims[oi];
          if (!opener.canOpen || opener.rem <= 0) continue;
          if ((opener.canClose || closer.canOpen) && closer.orig % 3 !== 0 && (opener.orig + closer.orig) % 3 === 0) {
            continue;
          }
          matched = oi;
          break;
        }
        if (matched < 0) break;
        var op = delims[matched];
        var use = op.rem >= 2 && closer.rem >= 2 ? 2 : 1;
        var tag = use === 2 ? "strong" : "em";
        op.rem -= use;
        closer.rem -= use;
        op.openTags.unshift("<" + tag + ">");
        closer.closeTags.push("</" + tag + ">");
        // Clear any unclosed delimiters strictly between opener and closer
        for (var k = matched + 1; k < ci; k++) {
          delims[k].canOpen = false;
          delims[k].canClose = false;
        }
      }
    }
    for (var di = 0; di < delims.length; di++) {
      var d = delims[di];
      var leftStars = d.rem > 0 ? "*".repeat(d.rem) : "";
      tokens[d.tokIdx].val = d.closeTags.join("") + leftStars + d.openTags.join("");
    }
    return tokens.map(function (t) { return t.val; }).join("");
  }

  function inline(text) {
    var codes = [];
    var s = escapeHtml(text);
    // Preserve backtick code spans (including multi-backtick spans like `` ` ``) before emphasis/link/br transforms.
    s = replaceCodeSpans(s, function (c) {
      codes.push("<code>" + c + "</code>");
      return "\x00CODE" + (codes.length - 1) + "\x00";
    });
    // Allow explicit <br> / <br/> breaks and unescape \| cleanly inside cells & text.
    s = s.replace(/&lt;br\s*\/?&gt;/gi, "<br>");
    s = s.replace(/\\\|/g, "|");
    // Inline images (rare, standalone images are handled at block level)
    s = s.replace(/!\[([^\]]*)\]\(([^)]+)\)/g, function (_, alt, src) {
      var imgSrc = src.trim();
      if (/^[a-z]+:/i.test(imgSrc)) return "";
      return '<img class="inline-img" alt="' + (alt.trim() || "Image") + '" data-rel="' + imgSrc + '" loading="lazy">';
    });
    // Links
    s = s.replace(/\[([^\]]+)\]\(([^)]+)\)/g, function (_, label, href) {
      var target = rewriteHref(href);
      var cls = /^ssf2mm:/i.test(target) ? ' class="open-mm-btn"' : "";
      var ext = /^https?:/i.test(target) ? ' target="_blank" rel="noopener"' : "";
      return '<a' + cls + ' href="' + target + '"' + ext + ">" + label + "</a>";
    });
    // Bold, italic (including nested bold+italic), strikethrough
    s = renderEmphasis(s);
    s = s.replace(/~~([^~]+)~~/g, "<del>$1</del>");
    // Restore code spans
    s = s.replace(/\x00CODE(\d+)\x00/g, function (_, i) {
      return codes[Number(i)] || "";
    });
    return s;
  }

  function stripMd(text) {
    var s = String(text || "");
    s = replaceCodeSpans(s, function (c) { return c; });
    s = s.replace(/\[([^\]]+)\]\([^)]+\)/g, "$1");
    s = renderEmphasis(s).replace(/<\/?(?:strong|em)>/g, "");
    return s
      .replace(/~~([^~]+)~~/g, "$1")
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

      // Collect lines of a fenced :::block (depth-aware, code-fence-aware)
      function collectFencedBlock(startIdx) {
        var buf = [];
        var idx = startIdx;
        var depth = 0;
        var fenceOpen = false;
        while (idx < lines.length) {
          var l = lines[idx];
          if (/^```/.test(l)) {
            fenceOpen = !fenceOpen;
            buf.push(l);
            idx++;
            continue;
          }
          if (!fenceOpen) {
            if (/^:::(steps|stuck|details|compare)(?:\s+.*)?\s*$/.test(l)) {
              depth++;
              buf.push(l);
              idx++;
              continue;
            }
            if (/^:::\s*$/.test(l)) {
              if (depth === 0) {
                idx++;
                break;
              }
              depth--;
              buf.push(l);
              idx++;
              continue;
            }
          }
          buf.push(l);
          idx++;
        }
        return { lines: buf, next: idx };
      }

      // Interactive Step-by-Step Story Player (:::steps ... :::step ... :::)
      var stepsOpen = line.match(/^:::steps(?:\s+(.*))?\s*$/);
      if (stepsOpen) {
        closeAllLists();
        dropPending();
        var steps = [];
        var curStep = null;
        var sNested = 0;
        var sFence = false;
        var explicitStepClosers = false;
        i++;
        while (i < lines.length) {
          var sl = lines[i];
          if (/^```/.test(sl)) {
            sFence = !sFence;
            if (!curStep) {
              curStep = { title: "Step 1", lines: [] };
              steps.push(curStep);
            }
            curStep.lines.push(sl);
            i++;
            continue;
          }
          if (!sFence) {
            var stepMatch = sl.match(/^:::step(?:\s+(.*))?\s*$/);
            if (stepMatch) {
              while (sNested > 0 && curStep) {
                curStep.lines.push(":::");
                sNested--;
              }
              curStep = { title: (stepMatch[1] || "").trim(), lines: [] };
              steps.push(curStep);
              i++;
              continue;
            }
            if (/^:::(stuck|details|compare)(?:\s+.*)?\s*$/.test(sl)) {
              if (!curStep) {
                curStep = { title: "Step 1", lines: [] };
                steps.push(curStep);
              }
              sNested++;
              curStep.lines.push(sl);
              i++;
              continue;
            }
            if (/^:::\s*$/.test(sl)) {
              if (sNested > 0) {
                sNested--;
                if (curStep) curStep.lines.push(sl);
                i++;
                continue;
              }
              // Peek past blank lines: if another :::step follows, treat this ::: as an optional step-closer.
              var pk = i + 1;
              while (pk < lines.length && /^\s*$/.test(lines[pk])) pk++;
              if (pk < lines.length && /^:::step(?:\s|$)/.test(lines[pk])) {
                explicitStepClosers = true;
                i++;
                continue;
              }
              if (explicitStepClosers && pk < lines.length && /^:::\s*$/.test(lines[pk])) {
                i = pk + 1;
                break;
              }
              i++;
              break;
            }
          }
          if (!curStep) {
            if (!/^\s*$/.test(sl)) {
              curStep = { title: "Step 1", lines: [sl] };
              steps.push(curStep);
            }
          } else {
            curStep.lines.push(sl);
          }
          i++;
        }
        while (sNested > 0 && curStep) {
          curStep.lines.push(":::");
          sNested--;
        }
        if (steps.length) {
          var total = steps.length;
          var pct = Math.round((1 / total) * 100);
          var cleanStepTitle = function (rawTitle, idx) {
            var cleaned = String(rawTitle || "").trim().replace(/^(?:step\s+\d+\s*[:.\-\u2013\u2014]?\s*|\d+[.)]\s+)/i, "").trim();
            return cleaned || "Step " + (idx + 1);
          };
          var dotsHtml = steps
            .map(function (st, si) {
              var stTitle = stripMd(cleanStepTitle(st.title, si));
              var lbl = "Step " + (si + 1) + ": " + stTitle;
              return (
                '<button type="button" class="step-dot' +
                (si === 0 ? " is-active" : "") +
                '" data-step="' +
                si +
                '" role="tab" aria-selected="' +
                (si === 0 ? "true" : "false") +
                '" aria-label="' +
                escapeHtml(lbl) +
                '" title="' +
                escapeHtml(lbl) +
                '"><span>' +
                (si + 1) +
                "</span></button>"
              );
            })
            .join("");
          var slidesHtml = steps
            .map(function (st, si) {
              var headingText = inline(cleanStepTitle(st.title, si));
              return (
                '<div class="step-slide' +
                (si === 0 ? " is-active" : "") +
                '" data-step="' +
                si +
                '" role="tabpanel">' +
                '<div class="step-slide-head">' +
                '<span class="step-num-badge">Step ' +
                (si + 1) +
                "</span>" +
                '<h4 class="step-title">' +
                headingText +
                "</h4>" +
                "</div>" +
                '<div class="step-slide-body">' +
                renderMarkdown(st.lines.join("\n")) +
                "</div>" +
                "</div>"
              );
            })
            .join("\n");
          html.push(
            '<section class="step-player" data-mode="slide" data-index="0" data-total="' +
              total +
              '" tabindex="0" aria-label="Interactive step-by-step walkthrough">' +
              '<div class="step-topbar">' +
              '<div class="step-counter" aria-live="polite">Step <strong>1</strong> of <strong>' +
              total +
              "</strong></div>" +
              '<div class="step-dots" role="tablist" aria-label="Walkthrough steps">' +
              dotsHtml +
              "</div>" +
              '<button type="button" class="step-mode-btn" aria-pressed="false">View All Steps</button>' +
              "</div>" +
              '<div class="step-progress-bar" aria-hidden="true"><div class="step-progress-fill" style="width:' +
              pct +
              '%"></div></div>' +
              '<div class="step-slides">' +
              slidesHtml +
              "</div>" +
              '<div class="step-controls">' +
              '<button type="button" class="step-btn step-prev" disabled>&#9664; Prev Step</button>' +
              '<span class="step-controls-status" aria-hidden="true">1 / ' +
              total +
              "</span>" +
              '<button type="button" class="step-btn step-next"' +
              (total <= 1 ? " disabled" : "") +
              ">Next Step &#9654;</button>" +
              "</div>" +
              "</section>"
          );
        }
        continue;
      }

      // Side-by-Side Before/After Visual Comparison (:::compare Left | Right ... === ... :::)
      var compareOpen = line.match(/^:::compare(?:\s+(.*))?\s*$/);
      if (compareOpen) {
        closeAllLists();
        dropPending();
        var rawLabels = (compareOpen[1] || "").trim();
        var splitPipe = rawLabels.indexOf("|");
        var leftLabel = splitPipe >= 0 ? rawLabels.slice(0, splitPipe).trim() : rawLabels;
        var rightLabel = splitPipe >= 0 ? rawLabels.slice(splitPipe + 1).trim() : "";
        if (!leftLabel) leftLabel = "Before";
        if (!rightLabel) rightLabel = "After";
        var cmpBlock = collectFencedBlock(i + 1);
        i = cmpBlock.next;
        var leftLines = [];
        var rightLines = [];
        var onRight = false;
        var cFence = false;
        cmpBlock.lines.forEach(function (cl) {
          if (/^```/.test(cl)) cFence = !cFence;
          if (!cFence && !onRight && /^={3,}\s*$/.test(cl.trim())) {
            onRight = true;
            return;
          }
          if (onRight) rightLines.push(cl);
          else leftLines.push(cl);
        });
        html.push(
          '<div class="compare-grid">' +
            '<div class="compare-pane compare-before">' +
            '<div class="compare-head"><span class="compare-badge compare-badge-before">' +
            inline(leftLabel) +
            "</span></div>" +
            '<div class="compare-body">' +
            renderMarkdown(leftLines.join("\n")) +
            "</div>" +
            "</div>" +
            '<div class="compare-pane compare-after">' +
            '<div class="compare-head"><span class="compare-badge compare-badge-after">' +
            inline(rightLabel) +
            "</span></div>" +
            '<div class="compare-body">' +
            renderMarkdown(rightLines.join("\n")) +
            "</div>" +
            "</div>" +
            "</div>"
        );
        continue;
      }

      // Collapsible troubleshooting tip inside steps or articles (:::stuck Title ... :::)
      var stuckOpen = line.match(/^:::stuck(?:\s+(.+))?\s*$/);
      if (stuckOpen) {
        closeAllLists();
        dropPending();
        var stuckSummary = (stuckOpen[1] || "Stuck on this step?").trim();
        var stuckBlock = collectFencedBlock(i + 1);
        i = stuckBlock.next;
        html.push(
          '<details class="stuck-tip"><summary><span class="stuck-badge" aria-hidden="true">?</span><span class="stuck-title">' +
            inline(stuckSummary) +
            '</span></summary><div class="stuck-body">' +
            renderMarkdown(stuckBlock.lines.join("\n")) +
            "</div></details>"
        );
        continue;
      }

      // Collapsible details block
      var details = line.match(/^:::details(?:\s+(.+))?\s*$/);
      if (details) {
        closeAllLists();
        dropPending();
        var summary = details[1] || "Details";
        var detBlock = collectFencedBlock(i + 1);
        i = detBlock.next;
        html.push(
          '<details class="fold"><summary>' +
            inline(summary) +
            "</summary>" +
            renderMarkdown(detBlock.lines.join("\n")) +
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
      var pHtml = inline(line);
      var doCue = pHtml.match(/^<strong>(Do this):?<\/strong>:?\s*([\s\S]*)$/i);
      var seeCue = !doCue && pHtml.match(/^<strong>(You should see):?<\/strong>:?\s*([\s\S]*)$/i);
      if (doCue) {
        html.push(
          '<div class="step-cue step-do"><span class="step-cue-badge">Do this</span>' +
            (doCue[2] ? '<div class="step-cue-text">' + doCue[2] + "</div>" : "") +
            "</div>"
        );
      } else if (seeCue) {
        html.push(
          '<div class="step-cue step-see"><span class="step-cue-badge">&#10003; You should see</span>' +
            (seeCue[2] ? '<div class="step-cue-text">' + seeCue[2] + "</div>" : "") +
            "</div>"
        );
      } else {
        html.push("<p>" + pHtml + "</p>");
      }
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
