using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;

namespace SSF2ModManager.Services.StagePorting
{
    /// <summary>
    /// Lexes and parses Rivals of Aether stage GML scripts into a compact JSON AST
    /// executed at runtime by <c>RoaGmlVm.as</c> inside the stage SWF.
    /// </summary>
    public static class RoaGmlParser
    {
        private enum TokKind
        {
            Eof,
            Ident,
            Number,
            String,
            LParen,
            RParen,
            LBrace,
            RBrace,
            LBracket,
            RBracket,
            Comma,
            Dot,
            Colon,
            Semicolon,
            Question,
            At,
            Plus,
            Minus,
            Star,
            Slash,
            Percent,
            Amp,
            Pipe,
            Caret,
            Tilde,
            Bang,
            Eq,
            EqEq,
            BangEq,
            Lt,
            LtEq,
            Gt,
            GtEq,
            LtLt,
            GtGt,
            AndAnd,
            OrOr,
            PlusPlus,
            MinusMinus,
            PlusEq,
            MinusEq,
            StarEq,
            SlashEq,
            PercentEq,
            AmpEq,
            PipeEq,
            CaretEq
        }

        private readonly record struct Tok(TokKind Kind, string Text);

        private static readonly Dictionary<string, JToken> BuiltinConstants = new(StringComparer.Ordinal)
        {
            ["true"] = 1,
            ["false"] = 0,
            ["noone"] = -4,
            ["all"] = -3,
            ["undefined"] = JValue.CreateNull(),
            ["pi"] = Math.PI,
            ["c_white"] = 0xFFFFFF,
            ["c_black"] = 0x000000,
            ["c_red"] = 0xFF0000,
            ["c_orange"] = 0xFF8000,
            ["c_yellow"] = 0xFFFF00,
            ["c_lime"] = 0x00FF00,
            ["c_green"] = 0x008000,
            ["c_aqua"] = 0x00FFFF,
            ["c_blue"] = 0x0000FF,
            ["c_purple"] = 0x800080,
            ["c_gray"] = 0x808080,
            ["c_grey"] = 0x808080,
            ["BG_LAYER_X"] = 1,
            ["BG_LAYER_Y"] = 2,
            ["BG_LAYER_PARALLAX_X"] = 3,
            ["BG_LAYER_PARALLAX_Y"] = 4,
            ["BG_LAYER_AUTOSCROLL_X"] = 5,
            ["BG_LAYER_AUTOSCROLL_Y"] = 6,
            ["BG_LAYER_ANIMSPD"] = 7,
            ["SD_X_POS"] = 0,
            ["SD_Y_POS"] = 1,
            ["SD_TOP_BLASTZONE"] = 2,
            ["SD_BOTTOM_BLASTZONE"] = 3,
            ["SD_SIDE_BLASTZONE"] = 4,
            ["INFO_STR_NAME"] = 1,
            ["INFO_STR_DESCRIPTION"] = 2,
            ["SET_SCALING"] = 1,
            ["SET_HITBOX_VIS"] = 2,
            ["SET_SEASON"] = 3,
            ["SC_HITSTUN"] = 1,
            ["PS_HITSTUN"] = 10,
            ["PS_TUMBLE"] = 11,
            ["PS_PRATFALL"] = 12,
            ["PS_IDLE_AIR"] = 13,
            ["PS_ATTACK_GROUND"] = 14,
            ["PS_ATTACK_AIR"] = 15,
            ["PS_RESPAWN"] = 16,
            ["AT_JAB"] = 1,
            ["AT_FTILT"] = 2,
            ["AT_DTILT"] = 3,
            ["AT_UTILT"] = 4,
            ["AT_DATTACK"] = 5,
            ["AT_FSTRONG"] = 6,
            ["AT_USTRONG"] = 7,
            ["AT_DSTRONG"] = 8,
            ["AT_NAIR"] = 9,
            ["AT_FAIR"] = 10,
            ["AT_BAIR"] = 11,
            ["AT_UAIR"] = 12,
            ["AT_DAIR"] = 13,
            ["AT_NSPECIAL"] = 14,
            ["AT_USPECIAL"] = 15,
            ["AT_FSPECIAL"] = 16,
            ["AT_DSPECIAL"] = 17,
            ["AT_TAUNT"] = 18,
            ["AT_EXTRA_1"] = 40,
            ["AT_EXTRA_2"] = 41,
            ["AT_EXTRA_3"] = 42,
            ["HG_HITBOX_TYPE"] = 1,
            ["HG_WINDOW"] = 2,
            ["HG_WINDOW_CREATION_FRAME"] = 3,
            ["HG_LIFETIME"] = 4,
            ["HG_HITBOX_X"] = 5,
            ["HG_HITBOX_Y"] = 6,
            ["HG_WIDTH"] = 7,
            ["HG_HEIGHT"] = 8,
            ["HG_SHAPE"] = 9,
            ["HG_PRIORITY"] = 10,
            ["HG_DAMAGE"] = 11,
            ["HG_ANGLE"] = 12,
            ["HG_BASE_KNOCKBACK"] = 13,
            ["HG_KNOCKBACK_SCALING"] = 14,
            ["HG_EFFECT"] = 15,
            ["HG_BASE_HITPAUSE"] = 16,
            ["HG_EXTRA_HITPAUSE"] = 17,
            ["HG_HITPAUSE_GROWTH"] = 18,
            ["HG_VISUAL_EFFECT"] = 19,
            ["HG_HIT_SFX"] = 20,
            ["HG_ANGLE_FLIPPER"] = 21,
            ["HG_HITSTUN_MULTIPLIER"] = 22,
            ["HG_HIT_LOCKOUT"] = 23,
            ["HG_HITPAUSE_SCALING"] = 23,
            ["HG_PROJECTILE_GRAVITY"] = 24,
            ["HG_PROJECTILE_AIR_FRICTION"] = 25,
            ["HG_PROJECTILE_GROUND_FRICTION"] = 26,
            ["HG_PROJECTILE_HSPEED"] = 28,
            ["HG_PROJECTILE_VSPEED"] = 29,
            ["HG_PROJECTILE_SPRITE"] = 30,
            ["HG_PROJECTILE_MASK"] = 31,
            ["HG_PROJECTILE_ANIM_SPEED"] = 32,
            ["HG_PROJECTILE_WALL_BEHAVIOR"] = 33,
            ["HG_PROJECTILE_GROUND_BEHAVIOR"] = 34,
            ["HG_PROJECTILE_DESTROY_EFFECT"] = 35,
            ["HG_PROJECTILE_IS_TRANSCENDENT"] = 36,
            ["HG_PROJECTILE_ENEMY_BEHAVIOR"] = 37,
            ["HG_PROJECTILE_DOES_NOT_REFLECT"] = 38,
            ["HG_PROJECTILE_UNBASHABLE"] = 39,
            ["HG_PROJECTILE_PLASMA_SAFE"] = 40,
            ["HG_IGNORES_PROJECTILES"] = 41,
            ["HFX_WRA_WIND_HUGE"] = 301,
            ["HFX_MOL_EXPLODE_HIT"] = 302,
            ["HFX_ORI_ORANGE_SMALL"] = 303
        };

        private static readonly Regex ArticleScriptRegex = new(
            @"^article(\d+)_(init|update|draw|post_draw|hit)\.gml$",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex DefineHeaderRegex = new(
            @"^\s*#define\s+([A-Za-z_]\w*)(?:\s*\(([^)]*)\))?\s*$",
            RegexOptions.Multiline | RegexOptions.Compiled);

        public static JObject? CompileStageScripts(
            string stageDir,
            Dictionary<string, (double Ox, double Oy)> initialOffsets,
            out HashSet<string> referencedPlatformSprites,
            out HashSet<int> hudMusicArticleNums)
        {
            referencedPlatformSprites = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            hudMusicArticleNums = new HashSet<int>();

            var scriptsDir = Path.Combine(stageDir, "scripts");
            if (!Directory.Exists(scriptsDir))
                return null;

            var rawFiles = new List<(string RelName, string Text)>();
            foreach (var fp in Directory.GetFiles(scriptsDir, "*.gml", SearchOption.TopDirectoryOnly)
                         .OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
            {
                var fn = Path.GetFileName(fp);
                if (fn.Equals("draw_hud.gml", StringComparison.OrdinalIgnoreCase)
                    || fn.Equals("_README.gml", StringComparison.OrdinalIgnoreCase)
                    || fn.StartsWith("READ ME", StringComparison.OrdinalIgnoreCase)
                    || fn.StartsWith("article96_", StringComparison.OrdinalIgnoreCase))
                    continue;
                rawFiles.Add((fn, File.ReadAllText(fp)));
            }

            var attacksDir = Path.Combine(scriptsDir, "attacks");
            if (Directory.Exists(attacksDir))
            {
                foreach (var fp in Directory.GetFiles(attacksDir, "*.gml", SearchOption.TopDirectoryOnly)
                             .OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
                {
                    var fn = Path.GetFileName(fp);
                    if (fn.Equals("hitbox.gml", StringComparison.OrdinalIgnoreCase)
                        || fn.Equals("hitboxes.gml", StringComparison.OrdinalIgnoreCase))
                        rawFiles.Add(("attacks/" + fn, File.ReadAllText(fp)));
                }
            }

            if (rawFiles.Count == 0)
                return null;

            var macros = new Dictionary<string, List<Tok>>(StringComparer.Ordinal);
            foreach (var (_, txt) in rawFiles)
            {
                var stripped = StripComments(txt);
                foreach (var rawLine in stripped.Split('\n'))
                {
                    var line = rawLine.Trim();
                    if (!line.StartsWith("#macro ", StringComparison.Ordinal))
                        continue;
                    var rest = line[7..].Trim();
                    var sp = rest.IndexOfAny(new[] { ' ', '\t' });
                    if (sp <= 0) continue;
                    var name = rest[..sp].Trim();
                    var val = rest[(sp + 1)..].Trim();
                    if (name.Length > 0 && val.Length > 0)
                        macros[name] = Tokenize(val, null).Where(t => t.Kind != TokKind.Eof).ToList();
                }
            }

            var scriptsObj = new JObject();
            var funcsObj = new JObject();
            var articleRaw = new Dictionary<int, Dictionary<string, string>>();

            void CompileBodyAndFuncs(string key, string rawText)
            {
                var clean = StripCommentsAndDirectives(rawText);
                var matches = DefineHeaderRegex.Matches(clean);
                if (matches.Count == 0)
                {
                    var body = ParseBlockFromSource(clean, macros);
                    if (body.Count > 0)
                        scriptsObj[key] = body;
                    return;
                }

                var mainPart = clean[..matches[0].Index];
                var mainBody = ParseBlockFromSource(mainPart, macros);
                if (mainBody.Count > 0)
                    scriptsObj[key] = mainBody;

                for (var i = 0; i < matches.Count; i++)
                {
                    var m = matches[i];
                    var fnName = m.Groups[1].Value.Trim();
                    var paramList = new JArray();
                    if (m.Groups[2].Success)
                    {
                        foreach (var p in m.Groups[2].Value.Split(',', StringSplitOptions.RemoveEmptyEntries))
                        {
                            var pn = p.Trim();
                            if (pn.Length > 0) paramList.Add(pn);
                        }
                    }
                    var start = m.Index + m.Length;
                    var end = (i + 1 < matches.Count) ? matches[i + 1].Index : clean.Length;
                    var fnSource = clean[start..end];
                    var fnBody = ParseBlockFromSource(fnSource, macros);
                    funcsObj[fnName] = new JObject
                    {
                        ["params"] = paramList,
                        ["body"] = fnBody
                    };
                }
            }

            foreach (var (rel, txt) in rawFiles)
            {
                if (rel.StartsWith("attacks/", StringComparison.OrdinalIgnoreCase))
                {
                    CompileBodyAndFuncs("hitbox_init", txt);
                    continue;
                }

                var am = ArticleScriptRegex.Match(rel);
                if (am.Success)
                {
                    var num = int.Parse(am.Groups[1].Value, CultureInfo.InvariantCulture);
                    var ev = am.Groups[2].Value.ToLowerInvariant();
                    if (!articleRaw.TryGetValue(num, out var dict))
                    {
                        dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                        articleRaw[num] = dict;
                    }
                    dict[ev] = txt;
                    CompileBodyAndFuncs($"article_{num}_{ev}", txt);
                    continue;
                }

                var stem = Path.GetFileNameWithoutExtension(rel).ToLowerInvariant();
                if (stem is "load" or "init" or "update" or "pre_draw" or "post_draw" or "npc_hit_player" or "npc_got_parried" or "player_death")
                    CompileBodyAndFuncs(stem, txt);
            }

            // Identify HUD music display articles (cover, music_display_bg, introo)
            foreach (var (num, evs) in articleRaw)
            {
                var initTxt = evs.TryGetValue("init", out var it) ? it : "";
                var updTxt = evs.TryGetValue("update", out var ut) ? ut : "";
                if (initTxt.Contains("\"cover\"", StringComparison.OrdinalIgnoreCase)
                    || initTxt.Contains("\"music_display_bg\"", StringComparison.OrdinalIgnoreCase)
                    || initTxt.Contains("\"introo\"", StringComparison.OrdinalIgnoreCase)
                    || (updTxt.Contains("view_get_xview", StringComparison.OrdinalIgnoreCase)
                        && updTxt.Contains("cur_song", StringComparison.OrdinalIgnoreCase)))
                {
                    hudMusicArticleNums.Add(num);
                    foreach (var ev in evs.Keys)
                        scriptsObj.Remove($"article_{num}_{ev}");
                }
            }

            // Detect sprites assigned to obj_stage_article_platform / obj_stage_article_solid in GML (e.g. Windy Valley, Poke Floats)
            var platSpriteCounts = new JObject();
            var platSpriteMeta = new JObject();
            bool hasDynPlatObject = rawFiles.Any(rf =>
                rf.Text.Contains("obj_stage_article_platform", StringComparison.OrdinalIgnoreCase)
                || rf.Text.Contains("obj_stage_article_solid", StringComparison.OrdinalIgnoreCase));
            if (hasDynPlatObject)
            {
                var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                var metaSolid = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
                var metaScale = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);

                // Determine which article numbers are spawned as obj_stage_article_solid vs obj_stage_article_platform
                var solidArtNums = new HashSet<int>();
                var platArtNums = new HashSet<int>();
                var spawnRx = new Regex(
                    @"instance_create\s*\([^,]+,[^,]+,\s*""(obj_stage_article_(?:solid|platform))""\s*,\s*(\d+)\s*\)",
                    RegexOptions.IgnoreCase);
                foreach (var (_, txt) in rawFiles)
                {
                    foreach (Match m in spawnRx.Matches(txt))
                    {
                        if (int.TryParse(m.Groups[2].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var aNum))
                        {
                            if (m.Groups[1].Value.EndsWith("_solid", StringComparison.OrdinalIgnoreCase))
                                solidArtNums.Add(aNum);
                            else
                                platArtNums.Add(aNum);
                        }
                    }
                }

                // Helper to detect image_xscale = 2 on a solid/platform article
                var artScales = new Dictionary<int, double>();
                foreach (var (num, evs) in articleRaw)
                {
                    if (evs.TryGetValue("init", out var it)
                        && Regex.IsMatch(it, @"\bimage_xscale\s*=\s*2(?:\.0)?\b", RegexOptions.IgnoreCase))
                    {
                        artScales[num] = 2.0;
                    }
                }

                // 1. Static literal sprite_get("plat..." / "solid...")
                foreach (var (_, txt) in rawFiles)
                {
                    foreach (Match sm in Regex.Matches(txt, @"sprite_get\s*\(\s*""([^""]+)""\s*\)", RegexOptions.IgnoreCase))
                    {
                        var sname = sm.Groups[1].Value.Trim();
                        if (sname.StartsWith("plat", StringComparison.OrdinalIgnoreCase)
                            || sname.StartsWith("solid", StringComparison.OrdinalIgnoreCase))
                        {
                            referencedPlatformSprites.Add(sname);
                            counts[sname] = counts.TryGetValue(sname, out var c) ? c + 1 : 1;
                            metaSolid[sname] = sname.StartsWith("solid", StringComparison.OrdinalIgnoreCase);
                            metaScale.TryAdd(sname, 1.0);
                        }
                    }
                }

                // 2. Dynamic prefix concatenation: sprite_get("prefix_" + var) / sprite_change_collision_mask("prefix_" + var)
                //    Expand matched prefixes against sprites/articles/*.png
                var dynPrefixes = new Dictionary<string, (bool IsSolid, double Scale)>(StringComparer.OrdinalIgnoreCase);
                var prefixRx = new Regex(
                    @"(?:sprite_get|sprite_change_collision_mask)\s*\(\s*""([A-Za-z0-9_]+)""\s*\+",
                    RegexOptions.IgnoreCase);
                foreach (var (num, evs) in articleRaw)
                {
                    bool isSolidArt = solidArtNums.Contains(num);
                    bool isPlatArt = platArtNums.Contains(num);
                    if (!isSolidArt && !isPlatArt)
                        continue;
                    double sc = artScales.TryGetValue(num, out var s) ? s : 1.0;
                    foreach (var evTxt in evs.Values)
                    {
                        foreach (Match pm in prefixRx.Matches(evTxt))
                        {
                            var pfx = pm.Groups[1].Value.Trim();
                            if (pfx.Length >= 2)
                                dynPrefixes[pfx] = (isSolidArt, sc);
                        }
                    }
                }

                if (dynPrefixes.Count > 0)
                {
                    var artSpritesDir = Path.Combine(stageDir, "sprites", "articles");
                    if (Directory.Exists(artSpritesDir))
                    {
                        var stripRx = new Regex(@"_strip\d+$", RegexOptions.IgnoreCase);
                        foreach (var png in Directory.GetFiles(artSpritesDir, "*.png", SearchOption.TopDirectoryOnly))
                        {
                            var stem = stripRx.Replace(Path.GetFileNameWithoutExtension(png), "");
                            foreach (var kv in dynPrefixes)
                            {
                                if (stem.StartsWith(kv.Key, StringComparison.OrdinalIgnoreCase))
                                {
                                    referencedPlatformSprites.Add(stem);
                                    counts[stem] = counts.TryGetValue(stem, out var c) ? c + 1 : 2;
                                    // Sprites containing "_plat" or starting with "plat" are pass-through platforms; others follow spawning article type
                                    bool sprIsPlat = stem.Contains("_plat", StringComparison.OrdinalIgnoreCase)
                                        || stem.StartsWith("plat", StringComparison.OrdinalIgnoreCase);
                                    metaSolid[stem] = kv.Value.IsSolid && !sprIsPlat;
                                    metaScale[stem] = kv.Value.Scale;
                                    break;
                                }
                            }
                        }
                    }
                }

                foreach (var kv in counts)
                {
                    platSpriteCounts[kv.Key] = Math.Clamp(kv.Value, 2, 6);
                    platSpriteMeta[kv.Key] = new JObject
                    {
                        ["isSolid"] = metaSolid.TryGetValue(kv.Key, out var sol) && sol,
                        ["scale"] = metaScale.TryGetValue(kv.Key, out var sc) ? sc : 1.0
                    };
                }
            }

            var hspArticles = new JArray();
            foreach (var (num, evs) in articleRaw.OrderBy(kv => kv.Key))
            {
                if (evs.TryGetValue("update", out var ut)
                    && Regex.IsMatch(ut, @"\bhsp\s*=", RegexOptions.IgnoreCase))
                {
                    hspArticles.Add(num);
                }
            }

            if (scriptsObj.Count == 0 && funcsObj.Count == 0)
                return null;

            return new JObject
            {
                ["scripts"] = scriptsObj,
                ["functions"] = funcsObj,
                ["dynPlatSpriteCounts"] = platSpriteCounts,
                ["dynPlatSpriteMeta"] = platSpriteMeta,
                ["hspArticles"] = hspArticles
            };
        }

        public static JObject? CompileCrusadeStageScripts(
            string assetDir,
            JObject initGlobals,
            JObject initSelf,
            Dictionary<int, string> spriteIdToKey,
            Dictionary<int, string> soundIdToName,
            double roomW,
            double roomH,
            double centerX,
            double centerY,
            double scale)
        {
            if (string.IsNullOrWhiteSpace(assetDir) || !Directory.Exists(assetDir))
                return null;

            var stepFile = Directory.GetFiles(assetDir, "*", SearchOption.AllDirectories)
                .FirstOrDefault(f => Path.GetFileName(f).Equals("scr_step.txt", StringComparison.OrdinalIgnoreCase));
            if (stepFile == null)
                return null;

            var stepSrc = File.ReadAllText(stepFile, Encoding.Latin1);
            var stripped = StripComments(stepSrc).Trim();
            if (string.IsNullOrWhiteSpace(stripped))
                return null;

            var scriptsObj = new JObject();
            var funcsObj = new JObject();
            var macros = new Dictionary<string, List<Tok>>(StringComparer.Ordinal);

            // Strip // and /* */ comments first: apostrophes in comments (e.g. "Wiggler's") otherwise
            // open a string literal that swallows the rest of the script.
            scriptsObj["crusade_step"] = ParseBlockFromSource(StripComments(stepSrc), macros);

            for (var u = 0; u < 16; u++)
            {
                var uName = $"scr_user{u}.txt";
                var uFile = Directory.GetFiles(assetDir, "*", SearchOption.AllDirectories)
                    .FirstOrDefault(f => Path.GetFileName(f).Equals(uName, StringComparison.OrdinalIgnoreCase));
                if (uFile != null)
                {
                    var uSrc = File.ReadAllText(uFile, Encoding.Latin1);
                    var uStmts = ParseBlockFromSource(StripComments(uSrc), macros);
                    if (uStmts.Count > 0)
                        scriptsObj[$"crusade_user{u}"] = uStmts;
                }
            }

            var sprMap = new JObject();
            foreach (var kv in spriteIdToKey)
                sprMap[kv.Key.ToString(CultureInfo.InvariantCulture)] = kv.Value;

            var sfxMap = new JObject();
            foreach (var kv in soundIdToName)
                sfxMap[kv.Key.ToString(CultureInfo.InvariantCulture)] = kv.Value;

            return new JObject
            {
                ["flavor"] = "crusade",
                ["roomW"] = roomW,
                ["roomH"] = roomH,
                ["centerX"] = centerX,
                ["centerY"] = centerY,
                ["gmlScale"] = scale,
                ["scripts"] = scriptsObj,
                ["functions"] = funcsObj,
                ["initGlobals"] = initGlobals,
                ["initSelf"] = initSelf,
                ["crusadeSprites"] = sprMap,
                ["crusadeSounds"] = sfxMap
            };
        }

        private static JArray ParseBlockFromSource(string src, Dictionary<string, List<Tok>>? macros = null)
        {
            var tokens = Tokenize(src, macros);
            var parser = new Parser(tokens);
            return parser.ParseTopLevel();
        }

        private static string StripComments(string text)
        {
            var sb = new StringBuilder(text.Length);
            var i = 0;
            while (i < text.Length)
            {
                var c = text[i];
                if (c == '"' || c == '\'')
                {
                    var quote = c;
                    sb.Append(c);
                    i++;
                    while (i < text.Length)
                    {
                        var sc = text[i++];
                        sb.Append(sc);
                        if (sc == '\\' && i < text.Length)
                            sb.Append(text[i++]);
                        else if (sc == quote)
                            break;
                    }
                    continue;
                }
                if (c == '/' && i + 1 < text.Length && text[i + 1] == '/')
                {
                    i += 2;
                    while (i < text.Length && text[i] != '\n') i++;
                    continue;
                }
                if (c == '/' && i + 1 < text.Length && text[i + 1] == '*')
                {
                    i += 2;
                    while (i + 1 < text.Length && !(text[i] == '*' && text[i + 1] == '/'))
                    {
                        if (text[i] == '\n') sb.Append('\n');
                        i++;
                    }
                    i += 2;
                    continue;
                }
                sb.Append(c);
                i++;
            }
            return sb.ToString();
        }

        private static string StripCommentsAndDirectives(string text)
        {
            var noComments = StripComments(text);
            var sb = new StringBuilder(noComments.Length);
            foreach (var rawLine in noComments.Split('\n'))
            {
                var trim = rawLine.TrimStart();
                if (trim.StartsWith("#macro ", StringComparison.Ordinal)
                    || trim.StartsWith("#region", StringComparison.Ordinal)
                    || trim.StartsWith("#endregion", StringComparison.Ordinal))
                {
                    sb.Append('\n');
                    continue;
                }
                sb.Append(rawLine).Append('\n');
            }
            return sb.ToString();
        }

        private static List<Tok> Tokenize(string src, Dictionary<string, List<Tok>>? macros)
        {
            var list = new List<Tok>();
            var i = 0;
            while (i < src.Length)
            {
                var c = src[i];
                if (char.IsWhiteSpace(c)) { i++; continue; }

                if (c == '"' || c == '\'')
                {
                    var quote = c;
                    i++;
                    var sb = new StringBuilder();
                    while (i < src.Length)
                    {
                        var sc = src[i++];
                        if (sc == '\\' && i < src.Length)
                        {
                            var esc = src[i++];
                            sb.Append(esc switch { 'n' => '\n', 'r' => '\r', 't' => '\t', _ => esc });
                        }
                        else if (sc == quote) break;
                        else sb.Append(sc);
                    }
                    list.Add(new Tok(TokKind.String, sb.ToString()));
                    continue;
                }

                if (c == '$' && i + 1 < src.Length && IsHexDigit(src[i + 1]))
                {
                    var start = i + 1;
                    i++;
                    while (i < src.Length && IsHexDigit(src[i])) i++;
                    var val = long.Parse(src[start..i], NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                    list.Add(new Tok(TokKind.Number, val.ToString(CultureInfo.InvariantCulture)));
                    continue;
                }

                if (char.IsDigit(c) || (c == '.' && i + 1 < src.Length && char.IsDigit(src[i + 1])))
                {
                    var start = i;
                    if (c == '0' && i + 1 < src.Length && (src[i + 1] == 'x' || src[i + 1] == 'X'))
                    {
                        i += 2;
                        while (i < src.Length && IsHexDigit(src[i])) i++;
                        var hv = long.Parse(src[(start + 2)..i], NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                        list.Add(new Tok(TokKind.Number, hv.ToString(CultureInfo.InvariantCulture)));
                    }
                    else
                    {
                        while (i < src.Length && (char.IsDigit(src[i]) || src[i] == '.')) i++;
                        list.Add(new Tok(TokKind.Number, src[start..i]));
                    }
                    continue;
                }

                if (char.IsLetter(c) || c == '_')
                {
                    var start = i;
                    while (i < src.Length && (char.IsLetterOrDigit(src[i]) || src[i] == '_')) i++;
                    var id = src[start..i];
                    if (macros != null && macros.TryGetValue(id, out var expanded))
                        list.AddRange(expanded);
                    else
                    {
                        var kw = id switch
                        {
                            "mod" => TokKind.Percent,
                            "div" => TokKind.Slash,
                            "and" => TokKind.AndAnd,
                            "or" => TokKind.OrOr,
                            "not" => TokKind.Bang,
                            _ => (TokKind?)null
                        };
                        list.Add(kw.HasValue ? new Tok(kw.Value, id) : new Tok(TokKind.Ident, id));
                    }
                    continue;
                }

                var next = i + 1 < src.Length ? src[i + 1] : '\0';
                TokKind? two = (c, next) switch
                {
                    ('=', '=') => TokKind.EqEq,
                    ('!', '=') => TokKind.BangEq,
                    ('<', '>') => TokKind.BangEq,
                    ('<', '=') => TokKind.LtEq,
                    ('>', '=') => TokKind.GtEq,
                    ('<', '<') => TokKind.LtLt,
                    ('>', '>') => TokKind.GtGt,
                    ('&', '&') => TokKind.AndAnd,
                    ('|', '|') => TokKind.OrOr,
                    ('+', '+') => TokKind.PlusPlus,
                    ('-', '-') => TokKind.MinusMinus,
                    ('+', '=') => TokKind.PlusEq,
                    ('-', '=') => TokKind.MinusEq,
                    ('*', '=') => TokKind.StarEq,
                    ('/', '=') => TokKind.SlashEq,
                    ('%', '=') => TokKind.PercentEq,
                    ('&', '=') => TokKind.AmpEq,
                    ('|', '=') => TokKind.PipeEq,
                    ('^', '=') => TokKind.CaretEq,
                    _ => null
                };
                if (two.HasValue)
                {
                    list.Add(new Tok(two.Value, src.Substring(i, 2)));
                    i += 2;
                    continue;
                }

                TokKind? one = c switch
                {
                    '(' => TokKind.LParen,
                    ')' => TokKind.RParen,
                    '{' => TokKind.LBrace,
                    '}' => TokKind.RBrace,
                    '[' => TokKind.LBracket,
                    ']' => TokKind.RBracket,
                    ',' => TokKind.Comma,
                    '.' => TokKind.Dot,
                    ':' => TokKind.Colon,
                    ';' => TokKind.Semicolon,
                    '?' => TokKind.Question,
                    '@' => TokKind.At,
                    '+' => TokKind.Plus,
                    '-' => TokKind.Minus,
                    '*' => TokKind.Star,
                    '/' => TokKind.Slash,
                    '%' => TokKind.Percent,
                    '&' => TokKind.Amp,
                    '|' => TokKind.Pipe,
                    '^' => TokKind.Caret,
                    '~' => TokKind.Tilde,
                    '!' => TokKind.Bang,
                    '=' => TokKind.Eq,
                    '<' => TokKind.Lt,
                    '>' => TokKind.Gt,
                    _ => null
                };
                if (one.HasValue)
                    list.Add(new Tok(one.Value, c.ToString()));
                i++;
            }
            list.Add(new Tok(TokKind.Eof, ""));
            return list;
        }

        private static bool IsHexDigit(char c) =>
            (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');

        private sealed class Parser
        {
            private const int MaxParseSteps = 200_000;
            private readonly List<Tok> _toks;
            private int _pos;
            private int _parseSteps;

            public Parser(List<Tok> toks)
            {
                _toks = toks;
            }

            private Tok Cur => _pos < _toks.Count ? _toks[_pos] : new Tok(TokKind.Eof, "");
            private Tok Peek(int offset) => (_pos + offset < _toks.Count) ? _toks[_pos + offset] : new Tok(TokKind.Eof, "");
            private Tok Advance() { var t = Cur; _pos++; return t; }
            private bool Check(TokKind k) => Cur.Kind == k;
            private bool CheckId(string kw) => Cur.Kind == TokKind.Ident && Cur.Text == kw;
            private bool Match(TokKind k) { if (!Check(k)) return false; _pos++; return true; }
            private bool MatchId(string kw) { if (!CheckId(kw)) return false; _pos++; return true; }

            private void SkipSemis()
            {
                while (Check(TokKind.Semicolon)) _pos++;
            }

            public JArray ParseTopLevel()
            {
                var stmts = new JArray();
                while (!Check(TokKind.Eof) && _parseSteps++ < MaxParseSteps)
                {
                    SkipSemis();
                    if (Check(TokKind.Eof)) break;
                    var before = _pos;
                    var s = ParseStatement();
                    if (s != null) stmts.Add(s);
                    if (_pos == before) Advance();
                }
                return stmts;
            }

            private JToken? ParseStatement()
            {
                SkipSemis();
                if (Check(TokKind.Eof) || Check(TokKind.RBrace))
                    return null;

                if (Match(TokKind.LBrace))
                {
                    var body = new JArray();
                    while (!Check(TokKind.RBrace) && !Check(TokKind.Eof) && _parseSteps++ < MaxParseSteps)
                    {
                        SkipSemis();
                        if (Check(TokKind.RBrace) || Check(TokKind.Eof)) break;
                        var before = _pos;
                        var s = ParseStatement();
                        if (s != null) body.Add(s);
                        if (_pos == before) Advance();
                    }
                    Match(TokKind.RBrace);
                    return new JArray { "blk", body };
                }

                if (MatchId("var"))
                {
                    var decls = ParseVarDeclNoSemis();
                    SkipSemis();
                    return decls;
                }

                if (MatchId("if"))
                {
                    var cond = ParseCondExpr();
                    var thenStmt = ParseStatement() ?? new JArray { "blk", new JArray() };
                    SkipSemis();
                    JToken elseStmt = JValue.CreateNull();
                    if (MatchId("else"))
                        elseStmt = ParseStatement() ?? new JArray { "blk", new JArray() };
                    return new JArray { "if", cond, thenStmt, elseStmt };
                }

                if (MatchId("while"))
                {
                    var cond = ParseCondExpr();
                    var body = ParseStatement() ?? new JArray { "blk", new JArray() };
                    return new JArray { "while", cond, body };
                }

                if (MatchId("do"))
                {
                    var body = ParseStatement() ?? new JArray { "blk", new JArray() };
                    SkipSemis();
                    MatchId("until");
                    var cond = ParseCondExpr();
                    SkipSemis();
                    return new JArray { "do_until", body, cond };
                }

                if (MatchId("repeat"))
                {
                    var count = ParseCondExpr();
                    var body = ParseStatement() ?? new JArray { "blk", new JArray() };
                    return new JArray { "repeat", count, body };
                }

                if (MatchId("for"))
                {
                    Match(TokKind.LParen);
                    JToken init = JValue.CreateNull();
                    if (!Check(TokKind.Semicolon))
                    {
                        init = MatchId("var") ? ParseVarDeclNoSemis() : ParseSimpleAssignOrExpr();
                    }
                    Match(TokKind.Semicolon);
                    JToken cond = 1;
                    if (!Check(TokKind.Semicolon))
                        cond = ParseExpr();
                    Match(TokKind.Semicolon);
                    JToken step = JValue.CreateNull();
                    if (!Check(TokKind.RParen))
                        step = ParseSimpleAssignOrExpr();
                    Match(TokKind.RParen);
                    var body = ParseStatement() ?? new JArray { "blk", new JArray() };
                    return new JArray { "for", init, cond, step, body };
                }

                if (MatchId("switch"))
                {
                    var target = ParseCondExpr();
                    Match(TokKind.LBrace);
                    var cases = new JArray();
                    while (!Check(TokKind.RBrace) && !Check(TokKind.Eof) && _parseSteps++ < MaxParseSteps)
                    {
                        SkipSemis();
                        if (MatchId("case"))
                        {
                            var val = ParseExpr();
                            Match(TokKind.Colon);
                            var cStmts = ParseSwitchCaseBody();
                            cases.Add(new JArray { val, cStmts });
                        }
                        else if (MatchId("default"))
                        {
                            Match(TokKind.Colon);
                            var cStmts = ParseSwitchCaseBody();
                            cases.Add(new JArray { JValue.CreateNull(), cStmts });
                        }
                        else
                        {
                            // Unexpected token inside switch
                            Advance();
                        }
                    }
                    Match(TokKind.RBrace);
                    return new JArray { "switch", target, cases };
                }

                if (MatchId("with"))
                {
                    var target = ParseCondExpr();
                    var body = ParseStatement() ?? new JArray { "blk", new JArray() };
                    return new JArray { "with", target, body };
                }

                if (MatchId("break")) { SkipSemis(); return new JArray { "break" }; }
                if (MatchId("continue")) { SkipSemis(); return new JArray { "continue" }; }
                if (MatchId("exit")) { SkipSemis(); return new JArray { "exit" }; }
                if (MatchId("return"))
                {
                    if (Check(TokKind.Semicolon) || Check(TokKind.RBrace) || Check(TokKind.Eof))
                    {
                        SkipSemis();
                        return new JArray { "ret", JValue.CreateNull() };
                    }
                    var v = ParseExpr();
                    SkipSemis();
                    return new JArray { "ret", v };
                }

                var stmt = ParseSimpleAssignOrExpr();
                SkipSemis();
                return stmt;
            }

            private JArray ParseSwitchCaseBody()
            {
                var stmts = new JArray();
                while (!Check(TokKind.RBrace) && !Check(TokKind.Eof) && !CheckId("case") && !CheckId("default") && _parseSteps++ < MaxParseSteps)
                {
                    SkipSemis();
                    if (Check(TokKind.RBrace) || Check(TokKind.Eof) || CheckId("case") || CheckId("default"))
                        break;
                    var before = _pos;
                    var s = ParseStatement();
                    if (s != null) stmts.Add(s);
                    if (_pos == before) Advance();
                }
                return stmts;
            }

            private JToken ParseCondExpr()
            {
                return ParseExpr();
            }

            private JArray ParseVarDeclNoSemis()
            {
                var decls = new JArray { "var" };
                do
                {
                    if (!Check(TokKind.Ident)) break;
                    var name = Advance().Text;
                    JToken init = JValue.CreateNull();
                    if (Match(TokKind.Eq))
                        init = ParseExpr();
                    decls.Add(new JArray { name, init });
                } while (Match(TokKind.Comma));
                return decls;
            }

            private static bool IsLValue(JToken tok) =>
                tok is JArray arr && arr.Count > 0 && arr[0]?.ToString() is "id" or "dot" or "idx";

            private JToken ParseSimpleAssignOrExpr()
            {
                var savedPos = _pos;
                var lhs = ParsePostfix();
                if (IsLValue(lhs)
                    && (Check(TokKind.Eq) || Check(TokKind.PlusEq) || Check(TokKind.MinusEq)
                        || Check(TokKind.StarEq) || Check(TokKind.SlashEq) || Check(TokKind.PercentEq)
                        || Check(TokKind.AmpEq) || Check(TokKind.PipeEq) || Check(TokKind.CaretEq)))
                {
                    var op = Advance().Text;
                    var rhs = ParseExpr();
                    return new JArray { "set", op, lhs, rhs };
                }
                _pos = savedPos;
                return new JArray { "expr", ParseExpr() };
            }

            private JToken ParseExpr() => ParseTernary();

            private JToken ParseTernary()
            {
                var cond = ParseOr();
                if (Match(TokKind.Question))
                {
                    var t = ParseExpr();
                    Match(TokKind.Colon);
                    var f = ParseTernary();
                    return new JArray { "tern", cond, t, f };
                }
                return cond;
            }

            private JToken ParseOr()
            {
                var left = ParseAnd();
                while (Match(TokKind.OrOr) || MatchId("or"))
                    left = new JArray { "bin", "||", left, ParseAnd() };
                return left;
            }

            private JToken ParseAnd()
            {
                var left = ParseBitOr();
                while (Match(TokKind.AndAnd) || MatchId("and"))
                    left = new JArray { "bin", "&&", left, ParseBitOr() };
                return left;
            }

            private JToken ParseBitOr()
            {
                var left = ParseBitXor();
                while (Match(TokKind.Pipe))
                    left = new JArray { "bin", "|", left, ParseBitXor() };
                return left;
            }

            private JToken ParseBitXor()
            {
                var left = ParseBitAnd();
                while (Match(TokKind.Caret))
                    left = new JArray { "bin", "^", left, ParseBitAnd() };
                return left;
            }

            private JToken ParseBitAnd()
            {
                var left = ParseEquality();
                while (Match(TokKind.Amp))
                    left = new JArray { "bin", "&", left, ParseEquality() };
                return left;
            }

            private JToken ParseEquality()
            {
                var left = ParseRelational();
                while (true)
                {
                    if (Match(TokKind.EqEq) || Match(TokKind.Eq))
                        left = new JArray { "bin", "==", left, ParseRelational() };
                    else if (Match(TokKind.BangEq))
                        left = new JArray { "bin", "!=", left, ParseRelational() };
                    else
                        break;
                }
                return left;
            }

            private JToken ParseRelational()
            {
                var left = ParseShift();
                while (true)
                {
                    if (Match(TokKind.Lt)) left = new JArray { "bin", "<", left, ParseShift() };
                    else if (Match(TokKind.LtEq)) left = new JArray { "bin", "<=", left, ParseShift() };
                    else if (Match(TokKind.Gt)) left = new JArray { "bin", ">", left, ParseShift() };
                    else if (Match(TokKind.GtEq)) left = new JArray { "bin", ">=", left, ParseShift() };
                    else if (MatchId("in")) left = new JArray { "bin", "in", left, ParseShift() };
                    else if (CheckId("not") && Peek(1).Kind == TokKind.Ident && Peek(1).Text == "in")
                    {
                        Advance(); Advance();
                        left = new JArray { "bin", "not_in", left, ParseShift() };
                    }
                    else break;
                }
                return left;
            }

            private JToken ParseShift()
            {
                var left = ParseAdd();
                while (true)
                {
                    if (Match(TokKind.LtLt)) left = new JArray { "bin", "<<", left, ParseAdd() };
                    else if (Match(TokKind.GtGt)) left = new JArray { "bin", ">>", left, ParseAdd() };
                    else break;
                }
                return left;
            }

            private JToken ParseAdd()
            {
                var left = ParseMul();
                while (true)
                {
                    if (Match(TokKind.Plus)) left = new JArray { "bin", "+", left, ParseMul() };
                    else if (Match(TokKind.Minus)) left = new JArray { "bin", "-", left, ParseMul() };
                    else break;
                }
                return left;
            }

            private JToken ParseMul()
            {
                var left = ParseUnary();
                while (true)
                {
                    if (Match(TokKind.Star)) left = new JArray { "bin", "*", left, ParseUnary() };
                    else if (Match(TokKind.Slash)) left = new JArray { "bin", "/", left, ParseUnary() };
                    else if (Match(TokKind.Percent) || MatchId("mod")) left = new JArray { "bin", "%", left, ParseUnary() };
                    else if (MatchId("div")) left = new JArray { "bin", "div", left, ParseUnary() };
                    else break;
                }
                return left;
            }

            private JToken ParseUnary()
            {
                if (Match(TokKind.Bang) || MatchId("not"))
                    return new JArray { "un", "!", ParseUnary() };
                if (Match(TokKind.Minus))
                    return new JArray { "un", "-", ParseUnary() };
                if (Match(TokKind.Plus))
                    return ParseUnary();
                if (Match(TokKind.Tilde))
                    return new JArray { "un", "~", ParseUnary() };
                if (Match(TokKind.PlusPlus))
                    return new JArray { "pre", "++", ParsePostfix() };
                if (Match(TokKind.MinusMinus))
                    return new JArray { "pre", "--", ParsePostfix() };
                return ParsePostfix();
            }

            private JToken ParsePostfix()
            {
                var expr = ParsePrimary();
                while (true)
                {
                    if (Match(TokKind.LParen))
                    {
                        var args = new JArray();
                        if (!Check(TokKind.RParen))
                        {
                            do { args.Add(ParseExpr()); }
                            while (Match(TokKind.Comma) && !Check(TokKind.RParen));
                        }
                        Match(TokKind.RParen);
                        if (expr is JArray arr && arr.Count == 2 && arr[0]?.ToString() == "id")
                        {
                            var call = new JArray { "call", arr[1]!.ToString() };
                            foreach (var a in args) call.Add(a);
                            expr = call;
                        }
                        else
                        {
                            expr = new JArray { "call_dyn", expr, args };
                        }
                    }
                    else if (Match(TokKind.Dot))
                    {
                        var prop = Check(TokKind.Ident) ? Advance().Text : "";
                        expr = new JArray { "dot", expr, prop };
                    }
                    else if (Match(TokKind.LBracket))
                    {
                        Match(TokKind.At);
                        var idx0 = ParseExpr();
                        expr = new JArray { "idx", expr, idx0 };
                        while (Match(TokKind.Comma))
                        {
                            var idxNext = ParseExpr();
                            expr = new JArray { "idx", expr, idxNext };
                        }
                        Match(TokKind.RBracket);
                    }
                    else if (Match(TokKind.PlusPlus))
                    {
                        expr = new JArray { "post", "++", expr };
                    }
                    else if (Match(TokKind.MinusMinus))
                    {
                        expr = new JArray { "post", "--", expr };
                    }
                    else
                    {
                        break;
                    }
                }
                return expr;
            }

            private JToken ParsePrimary()
            {
                if (Check(TokKind.Number))
                {
                    var s = Advance().Text;
                    if (double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var d))
                        return d;
                    return 0.0;
                }
                if (Check(TokKind.String))
                    return Advance().Text;

                if (Match(TokKind.LParen))
                {
                    var e = ParseExpr();
                    Match(TokKind.RParen);
                    return e;
                }

                if (Match(TokKind.LBracket))
                {
                    var arr = new JArray { "arr" };
                    while (!Check(TokKind.RBracket) && !Check(TokKind.Eof))
                    {
                        arr.Add(ParseExpr());
                        if (!Match(TokKind.Comma)) break;
                    }
                    Match(TokKind.RBracket);
                    return arr;
                }

                if (Match(TokKind.LBrace))
                {
                    var obj = new JArray { "obj" };
                    while (!Check(TokKind.RBrace) && !Check(TokKind.Eof))
                    {
                        var key = (Check(TokKind.Ident) || Check(TokKind.String)) ? Advance().Text : "";
                        Match(TokKind.Colon);
                        var val = ParseExpr();
                        obj.Add(key);
                        obj.Add(val);
                        if (!Match(TokKind.Comma)) break;
                    }
                    Match(TokKind.RBrace);
                    return obj;
                }

                if (Check(TokKind.Ident))
                {
                    var id = Advance().Text;
                    if (BuiltinConstants.TryGetValue(id, out var cval))
                        return cval.DeepClone();
                    return new JArray { "id", id };
                }

                Advance();
                return JValue.CreateNull();
            }
        }

        private static readonly string[] UnsupportedGmlPrefixes =
        {
            "shader_", "surface_", "draw_surface", "draw_primitive_", "draw_vertex",
            "vertex_", "gpu_", "d3d_", "matrix_",
            "ds_grid_", "ds_priority_", "ds_queue_", "ds_stack_",
            "physics_", "mp_grid_", "mp_potential_", "path_", "timeline_",
            "part_system_", "part_type_", "part_emitter_", "part_particles_",
            "layer_tilemap_", "tilemap_", "camera_set_", "view_set_"
        };

        /// <summary>
        /// Walks compiled GML AST scripts/functions and returns any distinct unsupported
        /// GameMaker rendering/physics/data-structure calls that <c>RoaVm</c> cannot emulate.
        /// Used to auto-disable hazards on stages whose scripts rely on unsupported subsystems.
        /// </summary>
        public static List<string> FindUnsupportedHazardCalls(JObject? gmlProgram)
        {
            var found = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (gmlProgram == null)
                return new List<string>();

            var definedFns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (gmlProgram["functions"] is JObject fnObj)
            {
                foreach (var prop in fnObj.Properties())
                    definedFns.Add(prop.Name);
            }

            void Walk(JToken? tok)
            {
                if (tok is JArray arr)
                {
                    if (arr.Count >= 2 && arr[0]?.ToString() == "call")
                    {
                        var fn = arr[1]?.ToString() ?? "";
                        if (fn.Length > 0 && !definedFns.Contains(fn))
                        {
                            for (int p = 0; p < UnsupportedGmlPrefixes.Length; p++)
                            {
                                if (fn.StartsWith(UnsupportedGmlPrefixes[p], StringComparison.OrdinalIgnoreCase))
                                {
                                    found.Add(fn);
                                    break;
                                }
                            }
                        }
                    }
                    foreach (var child in arr)
                        Walk(child);
                }
                else if (tok is JObject obj)
                {
                    foreach (var prop in obj.Properties())
                        Walk(prop.Value);
                }
            }

            Walk(gmlProgram["scripts"]);
            Walk(gmlProgram["functions"]);
            return found.OrderBy(s => s, StringComparer.OrdinalIgnoreCase).ToList();
        }
    }
}
