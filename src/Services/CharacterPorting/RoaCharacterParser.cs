using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using SSF2ModManager.Services.StagePorting;

namespace SSF2ModManager.Services.CharacterPorting
{
    /// <summary>
    /// Parses a Rivals of Aether Workshop character folder (<c>type="0"</c>) into <see cref="PortedCharacterSpec"/>.
    /// </summary>
    public static class RoaCharacterParser
    {
        private static readonly Regex StripRegex = new(@"_strip(\d+)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex SpriteOffsetRegex = new(@"sprite_change_offset\s*\(\s*""([^""]+)""\s*,\s*([-+]?\d+(?:\.\d+)?)\s*,\s*([-+]?\d+(?:\.\d+)?)\s*\)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex SetColorRegex = new(@"set_color_profile_slot\s*\(\s*(\d+)\s*,\s*(\d+)\s*,\s*(\d+)\s*,\s*(\d+)\s*,\s*(\d+)\s*\)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex VarNumRegex = new(@"^\s*([A-Za-z_]\w*)\s*=\s*([-+]?\d+(?:\.\d+)?)\s*;?", RegexOptions.Multiline | RegexOptions.Compiled);
        private static readonly Regex SetAttackValRegex = new(@"set_attack_value\s*\(\s*[^,]+,\s*([A-Za-z0-9_]+)\s*,\s*([^\r\n;]+)\)\s*;?", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex SetWindowValRegex = new(@"set_window_value\s*\(\s*[^,]+,\s*([^,]+),\s*([A-Za-z0-9_]+)\s*,\s*([^\r\n;]+)\)\s*;?", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex SetHitboxValRegex = new(@"set_hitbox_value\s*\(\s*[^,]+,\s*([^,]+),\s*([A-Za-z0-9_]+)\s*,\s*([^\r\n;]+)\)\s*;?", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex SpriteGetArgRegex = new(@"(?:sprite_get|asset_get)\s*\(\s*""([^""]+)""\s*\)", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly (string RoaAttack, string Ssf2State, double DefaultDamage, double DefaultAngle, double DefaultBkb, double DefaultScale)[] AttackMap =
        {
            ("jab", "a", 4, 45, 35, 25),
            ("ftilt", "a_forward_tilt", 7, 38, 50, 55),
            ("utilt", "a_up_tilt", 7, 85, 55, 55),
            ("dtilt", "a_down", 6, 65, 48, 45),
            ("dattack", "a_forward", 8, 50, 60, 55),
            ("fstrong", "a_forwardsmash", 14, 40, 75, 85),
            ("ustrong", "a_up", 13, 88, 75, 85),
            ("dstrong", "a_downsmash", 12, 35, 70, 80),
            ("nair", "a_air", 7, 45, 50, 50),
            ("fair", "a_air_forward", 9, 40, 55, 65),
            ("bair", "a_air_backward", 10, 140, 60, 70),
            ("uair", "a_air_up", 8, 85, 55, 65),
            ("dair", "a_air_down", 9, 275, 55, 65),
            ("nspecial", "b", 6, 45, 45, 40),
            ("fspecial", "b_forward", 8, 45, 55, 50),
            ("uspecial", "b_up", 7, 80, 60, 55),
            ("dspecial", "b_down", 8, 70, 55, 50),
            ("taunt", "taunt", 0, 0, 0, 0)
        };

        private static readonly (string RoaSprite, string FrayAnim, int TicksPerFrame)[] BaseAnimMap =
        {
            ("idle", "stand", 3),
            ("walk", "walk_loop", 2),
            ("dash", "run", 2),
            ("dashstart", "dash", 2),
            ("dashturn", "skid", 2),
            ("jump", "jump_in", 2),
            ("jumpstart", "jump_in", 2),
            ("doublejump", "jump_midair", 2),
            ("fall", "fall_loop", 3),
            ("land", "land_light", 2),
            ("waveland", "land_heavy", 2),
            ("crouch", "crouch_loop", 3),
            ("hurt", "hurt", 2),
            ("bighurt", "hurt", 2),
            ("airdodge", "airdash_forward", 2),
            ("roll_forward", "roll", 2),
            ("parry", "shield_loop", 2),
            ("tech", "tech", 2),
            ("pratfall", "helpless", 3),
            ("walljump", "hang", 3),
            ("intro", "intro", 2),
            ("taunt", "emote", 2)
        };

        public static PortedCharacterSpec Parse(
            string charDir,
            string workDir,
            string? displayNameOverride = null)
        {
            var cfgPath = Path.Combine(charDir, "config.ini");
            if (!File.Exists(cfgPath))
                throw new FileNotFoundException("Rivals of Aether character config.ini was not found.", cfgPath);

            var ini = RoaStageParser.ParseIni(File.ReadAllText(cfgPath));
            var gen = ini.TryGetValue("general", out var gSec) ? gSec : new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            var rawName = gen.TryGetValue("name", out var gn) && !string.IsNullOrWhiteSpace(gn) ? gn.Trim() : Path.GetFileName(charDir);
            var displayName = !string.IsNullOrWhiteSpace(displayNameOverride) ? displayNameOverride!.Trim() : rawName;
            var workshopId = gen.TryGetValue("url", out var urlId) && !string.IsNullOrWhiteSpace(urlId) ? urlId.Trim() : Path.GetFileName(charDir);
            var author = gen.TryGetValue("author", out var ga) ? ga.Trim() : "";
            var desc = gen.TryGetValue("description", out var gd) ? gd.Trim() : "";

            var spec = new PortedCharacterSpec
            {
                SourceId = CrusadeStageParser.SanitizeId(displayName),
                DisplayName = displayName,
                Author = author,
                Description = desc,
                RoaWorkshopId = workshopId,
                IsVanilla = false,
                Scale = 1.75
            };

            var scriptsDir = Path.Combine(charDir, "scripts");
            var spritesDir = Path.Combine(charDir, "sprites");
            var procDir = Path.Combine(workDir, "roa_char_proc");
            Directory.CreateDirectory(procDir);

            // 1. Parse physics from init.gml
            var initPath = Path.Combine(scriptsDir, "init.gml");
            if (File.Exists(initPath))
            {
                var initText = File.ReadAllText(initPath);
                if (Regex.IsMatch(StripComments(initText), @"\bsmall_sprites\s*=\s*1\b"))
                    spec.Scale = 0.875;
                ParseInitPhysics(initText, spec.Stats);
            }

            // 2. Parse sprite offsets from load.gml
            var offsets = new Dictionary<string, (double Ox, double Oy)>(StringComparer.OrdinalIgnoreCase);
            var loadPath = Path.Combine(scriptsDir, "load.gml");
            if (File.Exists(loadPath))
            {
                foreach (Match m in SpriteOffsetRegex.Matches(File.ReadAllText(loadPath)))
                {
                    if (double.TryParse(m.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var ox)
                        && double.TryParse(m.Groups[3].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var oy))
                    {
                        offsets[m.Groups[1].Value.Trim()] = (ox, oy);
                    }
                }
            }

            // 3. Index sprites in sprites/
            var spriteFiles = IndexSprites(spritesDir);

            // Compute default foot-alignment baseline from idle sprite
            var footBaselineOffset = ComputeDefaultFootOffset(spriteFiles, offsets);

            // 4. Slice base movement/idle animations
            var sliceCache = new Dictionary<string, List<PortedCharFrame>>(StringComparer.OrdinalIgnoreCase);
            List<PortedCharFrame> SliceSprite(string spriteName, int ticksPerFrame, bool centerIfNoOffset = false)
            {
                var key = $"{spriteName}@{ticksPerFrame}@{centerIfNoOffset}";
                if (sliceCache.TryGetValue(key, out var cached))
                    return cached;
                if (!spriteFiles.TryGetValue(spriteName, out var sf))
                    return new List<PortedCharFrame>();

                offsets.TryGetValue(spriteName, out var off);
                var hasOff = offsets.ContainsKey(spriteName);
                var list = SliceStripPng(sf.Path, sf.Frames, procDir, spriteName, hasOff ? off.Ox : (double?)null, hasOff ? off.Oy : (double?)null, footBaselineOffset, centerIfNoOffset, ticksPerFrame);
                sliceCache[key] = list;
                return list;
            }

            foreach (var (roaSpr, frayAnim, ticks) in BaseAnimMap)
            {
                var frames = SliceSprite(roaSpr, ticks);
                if (frames.Count == 0 || spec.Animations.ContainsKey(frayAnim))
                    continue;
                var anim = new PortedCharAnim { Name = frayAnim };
                anim.Frames.AddRange(frames);
                spec.Animations[frayAnim] = anim;
            }

            // Ensure stand exists
            if (!spec.Animations.ContainsKey("stand") && spriteFiles.Count > 0)
            {
                var first = spriteFiles.Values.First();
                var frames = SliceStripPng(first.Path, first.Frames, procDir, "stand_fb", null, null, footBaselineOffset, false, 3);
                if (frames.Count > 0)
                {
                    var stand = new PortedCharAnim { Name = "stand" };
                    stand.Frames.AddRange(frames);
                    spec.Animations["stand"] = stand;
                }
            }

            // 5. Parse attack scripts (scripts/attacks/*.gml)
            var attacksDir = Path.Combine(scriptsDir, "attacks");
            var sfxRefs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var (roaAtk, ssf2State, defDmg, defAng, defBkb, defScale) in AttackMap)
            {
                var frayAnim = FrayAnimsMap(ssf2State);
                var gmlPath = Path.Combine(attacksDir, roaAtk + ".gml");
                var anim = new PortedCharAnim { Name = frayAnim };

                if (File.Exists(gmlPath))
                {
                    ParseAttackGml(
                        File.ReadAllText(gmlPath),
                        roaAtk,
                        ssf2State,
                        defDmg, defAng, defBkb, defScale,
                        spriteFiles,
                        SliceSprite,
                        anim,
                        spec,
                        sfxRefs);
                }
                else if (spriteFiles.ContainsKey(roaAtk))
                {
                    anim.Frames.AddRange(SliceSprite(roaAtk, 2));
                }

                if (anim.Frames.Count > 0)
                    spec.Animations[frayAnim] = anim;
            }

            // Also support air specials sharing ground special animations
            foreach (var (gAnim, aAnim) in new[]
            {
                ("special_neutral", "special_neutral_air"),
                ("special_side", "special_side_air"),
                ("special_up", "special_up_air"),
                ("special_down", "special_down_air")
            })
            {
                if (!spec.Animations.ContainsKey(aAnim) && spec.Animations.TryGetValue(gAnim, out var groundAnim))
                {
                    var clone = new PortedCharAnim
                    {
                        Name = aAnim,
                        Impulse = groundAnim.Impulse,
                        SfxName = groundAnim.SfxName,
                        FireProjectileSlot = groundAnim.FireProjectileSlot,
                        FireProjectileTick = groundAnim.FireProjectileTick
                    };
                    clone.Frames.AddRange(groundAnim.Frames);
                    clone.Hitboxes.AddRange(groundAnim.Hitboxes);
                    spec.Animations[aAnim] = clone;
                }
            }

            // 5b. Scan attack_update.gml for special movement impulses & ensure specials are playable
            var atkUpdatePath = Path.Combine(scriptsDir, "attack_update.gml");
            if (File.Exists(atkUpdatePath))
                ApplyAttackUpdateImpulses(File.ReadAllText(atkUpdatePath), spec);

            foreach (var upKey in new[] { "special_up", "special_up_air" })
            {
                if (spec.Animations.TryGetValue(upKey, out var upAnim) && (upAnim.Impulse == null || !(upAnim.Impulse.Vy < -4.0)))
                {
                    upAnim.Impulse = new PortedCharImpulse(2, upAnim.Impulse?.Vx ?? 2.5, -15.5);
                }
            }
            foreach (var sideKey in new[] { "special_side", "special_side_air" })
            {
                if (spec.Animations.TryGetValue(sideKey, out var sideAnim)
                    && sideAnim.Impulse == null
                    && string.IsNullOrEmpty(sideAnim.FireProjectileSlot))
                {
                    sideAnim.Impulse = new PortedCharImpulse(2, 9.0, null);
                }
            }

            // 6. Synthesize Smash-exclusive states (grab, throws, ledge, shield, dodge)
            SynthesizeSmashStates(spec);

            // 7. Parse colors.gml (+ init_shader.gml alt-0 base overrides) -> costumes & base palette recolor
            var colorsPath = Path.Combine(scriptsDir, "colors.gml");
            var initShaderPath = Path.Combine(scriptsDir, "init_shader.gml");
            var baseSlots = new List<(int R, int G, int B)>();
            var slotRanges = new Dictionary<int, (int H, int S, int V)>();
            var alt0Overrides = File.Exists(initShaderPath)
                ? ParseInitShaderAlt0Overrides(File.ReadAllText(initShaderPath))
                : new Dictionary<int, (int R, int G, int B)>();
            if (File.Exists(colorsPath))
                ParseColorsGml(File.ReadAllText(colorsPath), spec.Costumes, alt0Overrides, baseSlots, slotRanges);
            if (spec.Costumes.Count == 0)
                AddDefaultHueCostumes(spec.Costumes);

            // 8. Convert referenced SFX + common jump/hurt sounds
            ConvertWorkshopSfx(charDir, sfxRefs, spec.SfxWavPaths);

            // 9. Generate UI portraits/icons
            GenerateUiArt(charDir, spriteFiles, spec, procDir);

            // 10. Bake alt-0 shader base-costume recoloring into all sprites & UI portraits/icons
            var baseRemaps = BuildBaseRemapList(baseSlots, slotRanges, alt0Overrides);
            if (baseRemaps.Count > 0)
                BakeBasePaletteRemap(spec, baseRemaps);

            return spec;
        }

        private static string FrayAnimsMap(string ssf2State) => ssf2State switch
        {
            "a" => "jab1",
            "a_forward_tilt" => "tilt_forward",
            "a_up_tilt" => "tilt_up",
            "a_down" => "tilt_down",
            "a_forward" => "dash_attack",
            "a_forwardsmash" => "strong_forward_attack",
            "a_up" => "strong_up_attack",
            "a_downsmash" => "strong_down_attack",
            "a_air" => "aerial_neutral",
            "a_air_forward" => "aerial_forward",
            "a_air_backward" => "aerial_back",
            "a_air_up" => "aerial_up",
            "a_air_down" => "aerial_down",
            "b" => "special_neutral",
            "b_forward" => "special_side",
            "b_up" => "special_up",
            "b_down" => "special_down",
            "taunt" => "emote",
            _ => ssf2State
        };

        private static void ParseInitPhysics(string text, PortedCharStats stats)
        {
            text = StripComments(text);
            var vars = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
            foreach (Match m in VarNumRegex.Matches(text))
            {
                if (double.TryParse(m.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var val))
                    vars[m.Groups[1].Value] = val;
            }

            double Get(string key, double fallback) => vars.TryGetValue(key, out var v) ? v : fallback;

            var charH = Math.Clamp(Get("char_height", 52), 24, 110);
            stats.Height = Math.Clamp(Math.Round(charH * 0.875), 36, 62);
            stats.Width = Math.Clamp(Math.Round(charH * 0.55), 24, 46);

            var kbAdj = Math.Clamp(Get("knockback_adj", 1.0), 0.65, 1.45);
            stats.Weight = (int)Math.Clamp(Math.Round(100.0 / kbAdj), 70, 140);

            stats.NormXSpeed = Math.Clamp(Get("walk_speed", 3.25) * 0.90, 2.2, 4.6);
            stats.MaxXSpeed = Math.Clamp(Get("dash_speed", 6.5) * 0.88, 5.0, 9.2);
            stats.AccelStartDash = Math.Clamp(Get("initial_dash_speed", 6.5) * 0.82, 4.2, 8.2);
            stats.DecelRate = -Math.Clamp(Get("ground_friction", 0.55) * 1.85, 0.85, 1.55);
            stats.DecelRateAir = -Math.Clamp(Get("air_friction", 0.08) * 2.5, 0.18, 0.45);
            stats.DodgeSpeed = Math.Clamp(Get("roll_forward_max", 9.0) * 0.95, 7.5, 11.5);
            stats.RollSpeed = Math.Clamp(Get("roll_forward_max", 9.0) * 0.95, 7.5, 11.5);
            stats.Gravity = Math.Clamp(Get("gravity_speed", 0.52) * 1.45, 0.55, 1.15);
            stats.JumpSpeed = Math.Clamp(Get("jump_speed", 11.5) * 1.25, 10.0, 17.5);
            stats.ShortHopSpeed = Math.Clamp(Get("short_hop_speed", 7.5) * 1.15, 6.5, 12.0);
            stats.JumpSpeedMidair = Math.Clamp(Get("djump_speed", 11.0) * 1.25, 9.5, 17.0);
            stats.MaxJump = Math.Clamp((int)Math.Round(Get("max_djumps", 1)), 1, 5);
            stats.MaxYSpeed = Math.Clamp(Get("max_fall", 10.0) * 1.05, 7.0, 15.0);
            stats.FastFallSpeed = Math.Clamp(Get("fast_fall", 13.5) * 1.05, 10.0, 18.0);
            stats.AirAccel(Get("air_accel", 0.3));
        }

        private static void ApplyAttackUpdateImpulses(string gmlText, PortedCharacterSpec spec)
        {
            var clean = StripComments(gmlText);
            var map = new (string RoaConst, string FrayAnim)[]
            {
                ("AT_USPECIAL", "special_up"),
                ("AT_FSPECIAL", "special_side"),
                ("AT_DSPECIAL", "special_down"),
                ("AT_NSPECIAL", "special_neutral"),
            };
            foreach (var (roaConst, frayAnim) in map)
            {
                if (!spec.Animations.TryGetValue(frayAnim, out var anim) || anim.Impulse != null)
                    continue;
                var idx = clean.IndexOf(roaConst, StringComparison.OrdinalIgnoreCase);
                if (idx < 0) continue;
                var slice = clean.Substring(idx, Math.Min(900, clean.Length - idx));
                double? vx = null, vy = null;
                var mh = Regex.Match(slice, @"\bhsp\s*=\s*(-?\d+(?:\.\d+)?)\s*(?:\*\s*spr_dir)?");
                if (mh.Success && double.TryParse(mh.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var hx))
                    vx = Math.Clamp(hx * 1.25, -18, 18);
                var mv = Regex.Match(slice, @"\bvsp\s*=\s*(-?\d+(?:\.\d+)?)");
                if (mv.Success && double.TryParse(mv.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var vyVal))
                    vy = Math.Clamp(vyVal * 1.25, -22, 18);
                if (vx.HasValue || vy.HasValue)
                    anim.Impulse = new PortedCharImpulse(2, vx, vy);
            }
        }

        private static void AirAccel(this PortedCharStats stats, double roaAirAccel)
        {
            stats.AccelRateAir = Math.Clamp(roaAirAccel * 1.4, 0.25, 0.9);
        }

        private static Dictionary<string, (string Path, int Frames)> IndexSprites(string spritesDir)
        {
            var dict = new Dictionary<string, (string Path, int Frames)>(StringComparer.OrdinalIgnoreCase);
            if (!Directory.Exists(spritesDir))
                return dict;
            foreach (var file in Directory.GetFiles(spritesDir, "*.png", SearchOption.TopDirectoryOnly)
                         .OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
            {
                var stem = Path.GetFileNameWithoutExtension(file);
                var m = StripRegex.Match(stem);
                if (m.Success && int.TryParse(m.Groups[1].Value, out var f))
                    dict.TryAdd(stem[..m.Index], (file, Math.Max(1, f)));
                else
                    dict.TryAdd(stem, (file, 1));
            }
            return dict;
        }

        private static int ComputeDefaultFootOffset(
            Dictionary<string, (string Path, int Frames)> spriteFiles,
            Dictionary<string, (double Ox, double Oy)> offsets)
        {
            if (offsets.TryGetValue("idle", out var off))
                return (int)Math.Round(off.Oy);
            if (spriteFiles.TryGetValue("idle", out var sf))
            {
                try
                {
                    using var bmp = new Bitmap(sf.Path);
                    var fw = Math.Max(1, bmp.Width / Math.Max(1, sf.Frames));
                    for (var y = bmp.Height - 1; y >= 0; y--)
                    {
                        for (var x = 0; x < fw; x++)
                        {
                            if (bmp.GetPixel(x, y).A > 20)
                                return y + 1;
                        }
                    }
                    return bmp.Height;
                }
                catch { }
            }
            return 48;
        }

        private static void ParseAttackGml(
            string text,
            string roaAtk,
            string ssf2State,
            double defDmg,
            double defAng,
            double defBkb,
            double defScale,
            Dictionary<string, (string Path, int Frames)> spriteFiles,
            Func<string, int, bool, List<PortedCharFrame>> sliceSprite,
            PortedCharAnim anim,
            PortedCharacterSpec spec,
            HashSet<string> sfxRefs)
        {
            text = StripComments(text);

            string sprName = roaAtk;
            foreach (Match m in SetAttackValRegex.Matches(text))
            {
                if (m.Groups[1].Value.Equals("AG_SPRITE", StringComparison.OrdinalIgnoreCase))
                {
                    var sm = SpriteGetArgRegex.Match(m.Groups[2].Value);
                    if (sm.Success) sprName = sm.Groups[1].Value.Trim();
                }
            }
            if (!spriteFiles.ContainsKey(sprName) && spriteFiles.ContainsKey(roaAtk))
                sprName = roaAtk;

            var rawFrames = sliceSprite(sprName, 1, false);
            if (rawFrames.Count == 0)
                return;

            // Parse windows & hitboxes sequentially so variable indices (window_num++, hbox_num++, etc.) resolve accurately
            var winLen = new Dictionary<int, int>();
            var winAnimFrames = new Dictionary<int, int>();
            var winAnimStart = new Dictionary<int, int>();
            var winHsp = new Dictionary<int, double>();
            var winVsp = new Dictionary<int, double>();
            var hboxes = new Dictionary<int, Dictionary<string, string>>();
            var vars = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);

            foreach (var rawStmt in text.Split(new[] { '\r', '\n', ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var stmt = rawStmt.Trim();
                if (string.IsNullOrEmpty(stmt)) continue;

                var mWin = SetWindowValRegex.Match(stmt);
                if (mWin.Success)
                {
                    if (!TryEvalGmlNumber(mWin.Groups[1].Value, vars, out var wNum)) continue;
                    var wIdx = (int)Math.Round(wNum);
                    if (wIdx <= 0) continue;
                    var prop = mWin.Groups[2].Value.Trim().ToUpperInvariant();
                    var valStr = mWin.Groups[3].Value.Trim();
                    if (prop == "AG_WINDOW_SFX")
                    {
                        var sm = SpriteGetArgRegex.Match(valStr);
                        if (sm.Success)
                        {
                            var sfx = sm.Groups[1].Value.Trim();
                            anim.SfxName ??= sfx;
                            sfxRefs.Add(sfx);
                        }
                        continue;
                    }
                    if (!TryEvalGmlNumber(valStr, vars, out var num)) continue;
                    switch (prop)
                    {
                        case "AG_WINDOW_LENGTH": winLen[wIdx] = Math.Max(1, (int)Math.Round(num)); break;
                        case "AG_WINDOW_ANIM_FRAMES": winAnimFrames[wIdx] = Math.Max(1, (int)Math.Round(num)); break;
                        case "AG_WINDOW_ANIM_FRAME_START": winAnimStart[wIdx] = Math.Max(0, (int)Math.Round(num)); break;
                        case "AG_WINDOW_HSPEED": winHsp[wIdx] = num; break;
                        case "AG_WINDOW_VSPEED": winVsp[wIdx] = num; break;
                    }
                    continue;
                }

                var mHb = SetHitboxValRegex.Match(stmt);
                if (mHb.Success)
                {
                    if (!TryEvalGmlNumber(mHb.Groups[1].Value, vars, out var hNum)) continue;
                    var hIdx = (int)Math.Round(hNum);
                    if (hIdx <= 0) continue;
                    if (!hboxes.TryGetValue(hIdx, out var hd))
                    {
                        hd = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                        hboxes[hIdx] = hd;
                    }
                    var prop = mHb.Groups[2].Value.Trim().ToUpperInvariant();
                    var valStr = mHb.Groups[3].Value.Trim();
                    if (TryEvalGmlNumber(valStr, vars, out var evalVal))
                        hd[prop] = evalVal.ToString(CultureInfo.InvariantCulture);
                    else
                        hd[prop] = valStr;
                    continue;
                }

                var mInc = Regex.Match(stmt, @"^(?:(\+\+|--)\s*([A-Za-z_]\w*)|([A-Za-z_]\w*)\s*(\+\+|--))$");
                if (mInc.Success)
                {
                    var vName = mInc.Groups[2].Success ? mInc.Groups[2].Value : mInc.Groups[3].Value;
                    var op = mInc.Groups[1].Success ? mInc.Groups[1].Value : mInc.Groups[4].Value;
                    var cur = vars.TryGetValue(vName, out var cv) ? cv : 0.0;
                    vars[vName] = op == "++" ? cur + 1 : cur - 1;
                    continue;
                }

                var mAssign = Regex.Match(stmt, @"^(?:var\s+)?([A-Za-z_]\w*)\s*(\+=|-=|=)\s*(.+)$");
                if (mAssign.Success && !mAssign.Groups[3].Value.TrimStart().StartsWith("=", StringComparison.Ordinal))
                {
                    var vName = mAssign.Groups[1].Value;
                    var op = mAssign.Groups[2].Value;
                    if (TryEvalGmlNumber(mAssign.Groups[3].Value, vars, out var rhs))
                    {
                        var cur = vars.TryGetValue(vName, out var cv) ? cv : 0.0;
                        vars[vName] = op switch
                        {
                            "+=" => cur + rhs,
                            "-=" => cur - rhs,
                            _ => rhs
                        };
                    }
                }
            }

            // Build timeline frames scaled from 60fps RoA to 30fps SSF2 (1 tick = 2 RoA frames)
            var winStartTick = new Dictionary<int, int>();
            var curTick = 0;
            if (winLen.Count > 0)
            {
                var maxW = winLen.Keys.Max();
                for (var w = 1; w <= maxW; w++)
                {
                    winStartTick[w] = curTick;
                    var lenRoa = winLen.TryGetValue(w, out var l) ? l : 4;
                    var ssfTicks = Math.Max(1, (int)Math.Round(lenRoa * 0.5));
                    var af = winAnimFrames.TryGetValue(w, out var a) ? a : 1;
                    var st = winAnimStart.TryGetValue(w, out var s) ? s : Math.Min(rawFrames.Count - 1, w - 1);
                    var perFrame = Math.Max(1, ssfTicks / Math.Max(1, af));
                    var rem = ssfTicks;
                    for (var k = 0; k < af && rem > 0; k++)
                    {
                        var fIdx = Math.Clamp(st + k, 0, rawFrames.Count - 1);
                        var tk = (k == af - 1) ? rem : Math.Min(rem, perFrame);
                        var rf = rawFrames[fIdx];
                        anim.Frames.Add(rf with { Ticks = tk });
                        rem -= tk;
                    }
                    if (anim.Impulse == null && (winHsp.ContainsKey(w) || winVsp.ContainsKey(w)))
                    {
                        var vx = winHsp.TryGetValue(w, out var hv) ? (double?)Math.Clamp(hv * 1.25, -18, 18) : null;
                        var vy = winVsp.TryGetValue(w, out var vv) ? (double?)Math.Clamp(vv * 1.25, -22, 18) : null;
                        if (roaAtk is "uspecial" or "fspecial" or "dspecial" or "dattack")
                            anim.Impulse = new PortedCharImpulse(curTick, vx, vy);
                    }
                    curTick += ssfTicks;
                }
            }
            else
            {
                foreach (var rf in rawFrames)
                    anim.Frames.Add(rf with { Ticks = 2 });
            }

            const double worldScale = 0.875; // RoA HG_* hitbox coordinates/sizes are in 2x room pixels (1.75 * 0.5)
            foreach (var (_, hd) in hboxes.OrderBy(kv => kv.Key))
            {
                double Num(string k, double d) =>
                    hd.TryGetValue(k, out var s) && double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : d;

                var hType = (int)Math.Round(Num("HG_HITBOX_TYPE", 1));
                var win = (int)Math.Round(Num("HG_WINDOW", 2));
                var startTick = winStartTick.TryGetValue(win, out var wt) ? wt : Math.Min(anim.Frames.Count - 1, 2);
                var lifeRoa = Math.Max(2, (int)Math.Round(Num("HG_LIFETIME", 4)));
                var endTick = startTick + Math.Max(1, (int)Math.Round(lifeRoa * 0.5)) - 1;
                var dmg = Num("HG_DAMAGE", defDmg);
                var ang = Num("HG_ANGLE", defAng);
                var bkb = Math.Clamp(Num("HG_BASE_KNOCKBACK", 5.0) * 10.0, 20, 120);
                var kbScale = Math.Clamp(Num("HG_KNOCKBACK_SCALING", 0.5) * 100.0, 10, 130);
                var hitpause = (int)Math.Clamp(Math.Round(Num("HG_BASE_HITPAUSE", 4) * 0.5), 1, 10);

                if (hType == 2 && ssf2State.StartsWith("b", StringComparison.OrdinalIgnoreCase))
                {
                    var slot = ssf2State switch
                    {
                        "b_forward" => "fspec",
                        "b_up" => "uspec",
                        "b_down" => "dspec",
                        _ => "nspec"
                    };
                    var linkage = slot switch
                    {
                        "fspec" => "SideSpecialProjectile",
                        "uspec" => "UpSpecialProjectile",
                        "dspec" => "DownSpecialProjectile",
                        _ => "NeutralSpecialProjectile"
                    };
                    var pSpr = hd.TryGetValue("HG_PROJECTILE_SPRITE", out var ps) && SpriteGetArgRegex.Match(ps) is { Success: true } pm
                        ? pm.Groups[1].Value.Trim()
                        : "";
                    var pFrames = !string.IsNullOrEmpty(pSpr) ? sliceSprite(pSpr, 2, true) : new List<PortedCharFrame>();
                    if (pFrames.Count > 0 && !spec.Projectiles.Any(p => p.Slot == slot))
                    {
                        var proj = new PortedCharProjectile
                        {
                            Slot = slot,
                            LinkageId = linkage,
                            AnimName = "proj_" + slot,
                            Width = Math.Clamp(Num("HG_WIDTH", 24) * worldScale, 12, 56),
                            Height = Math.Clamp(Num("HG_HEIGHT", 24) * worldScale, 12, 56),
                            XSpeed = Math.Clamp(Num("HG_PROJECTILE_HSPEED", 7.0) * 1.3, 2, 18),
                            YSpeed = Math.Clamp(Num("HG_PROJECTILE_VSPEED", 0.0) * 1.3, -12, 12),
                            Gravity = Math.Clamp(Num("HG_PROJECTILE_GRAVITY", 0.0) * 1.2, 0, 1.2),
                            Lifetime = Math.Clamp((int)Math.Round(Num("HG_PROJECTILE_LIFETIME", 120) * 0.5), 20, 180),
                            Damage = dmg,
                            Angle = ang,
                            BaseKb = bkb > 0 ? bkb : defBkb,
                            KbScale = kbScale > 0 ? kbScale : defScale
                        };
                        proj.Frames.AddRange(pFrames);
                        spec.Projectiles.Add(proj);
                        anim.FireProjectileSlot = slot;
                        anim.FireProjectileTick = startTick;
                    }
                    continue;
                }

                var hx = Num("HG_HITBOX_X", 22);
                var hy = Num("HG_HITBOX_Y", -26);
                var hw = Math.Clamp(Num("HG_WIDTH", 34), 12, 140);
                var hh = Math.Clamp(Num("HG_HEIGHT", 34), 12, 140);
                anim.Hitboxes.Add(new PortedCharBox(
                    startTick, endTick,
                    (hx - hw * 0.5) * worldScale,
                    (hy - hh * 0.5) * worldScale,
                    hw * worldScale,
                    hh * worldScale,
                    dmg, ang, bkb, kbScale, hitpause));
            }

            if (roaAtk != "taunt" && anim.Hitboxes.Count == 0 && anim.FireProjectileSlot == null && anim.Frames.Count > 0)
            {
                var startTick = Math.Clamp(anim.Frames.Count / 3, 0, Math.Max(0, anim.Frames.Count - 1));
                var endTick = Math.Max(startTick, Math.Min(anim.Frames.Count - 1, startTick + 3));
                anim.Hitboxes.Add(new PortedCharBox(
                    startTick, endTick,
                    4 * worldScale, -44 * worldScale, 36 * worldScale, 36 * worldScale,
                    defDmg, defAng, defBkb, defScale, 4));
            }
        }

        private static bool TryEvalGmlNumber(string expr, Dictionary<string, double> vars, out double value)
        {
            value = 0;
            if (string.IsNullOrWhiteSpace(expr)) return false;
            var s = expr.Trim();
            if (double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
                return true;

            var pos = 0;
            bool ParseExpr(out double res)
            {
                if (!ParseTerm(out res)) return false;
                while (pos < s.Length)
                {
                    SkipWs();
                    if (pos < s.Length && (s[pos] == '+' || s[pos] == '-'))
                    {
                        var op = s[pos++];
                        if (!ParseTerm(out var rhs)) return false;
                        res = op == '+' ? res + rhs : res - rhs;
                    }
                    else break;
                }
                return true;
            }

            bool ParseTerm(out double res)
            {
                if (!ParseFactor(out res)) return false;
                while (pos < s.Length)
                {
                    SkipWs();
                    if (pos < s.Length && (s[pos] == '*' || s[pos] == '/'))
                    {
                        var op = s[pos++];
                        if (!ParseFactor(out var rhs)) return false;
                        res = op == '*' ? res * rhs : (Math.Abs(rhs) > 1e-9 ? res / rhs : 0);
                    }
                    else break;
                }
                return true;
            }

            bool ParseFactor(out double res)
            {
                res = 0;
                SkipWs();
                if (pos >= s.Length) return false;
                if (s[pos] == '+') { pos++; return ParseFactor(out res); }
                if (s[pos] == '-') { pos++; if (!ParseFactor(out res)) return false; res = -res; return true; }
                if (s[pos] == '(')
                {
                    pos++;
                    if (!ParseExpr(out res)) return false;
                    SkipWs();
                    if (pos < s.Length && s[pos] == ')') pos++;
                    return true;
                }
                var start = pos;
                if (char.IsDigit(s[pos]) || s[pos] == '.')
                {
                    while (pos < s.Length && (char.IsDigit(s[pos]) || s[pos] == '.')) pos++;
                    return double.TryParse(s[start..pos], NumberStyles.Float, CultureInfo.InvariantCulture, out res);
                }
                if (char.IsLetter(s[pos]) || s[pos] == '_')
                {
                    while (pos < s.Length && (char.IsLetterOrDigit(s[pos]) || s[pos] == '_')) pos++;
                    var id = s[start..pos];
                    return vars.TryGetValue(id, out res);
                }
                return false;
            }

            void SkipWs()
            {
                while (pos < s.Length && char.IsWhiteSpace(s[pos])) pos++;
            }

            if (!ParseExpr(out value)) return false;
            SkipWs();
            return pos == s.Length;
        }

        public static void SynthesizeSmashStates(PortedCharacterSpec spec)
        {
            void Alias(string target, string source)
            {
                if (!spec.Animations.ContainsKey(target) && spec.Animations.TryGetValue(source, out var src))
                    spec.Animations[target] = src;
            }

            Alias("walk_loop", "stand");
            Alias("run", "walk_loop");
            Alias("dash", "run");
            Alias("skid", "walk_loop");
            Alias("jump_in", "stand");
            Alias("jump_midair", "jump_in");
            Alias("fall_loop", "jump_in");
            Alias("land_light", "crouch_loop");
            Alias("land_heavy", "land_light");
            Alias("crouch_loop", "stand");
            Alias("shield_loop", "crouch_loop");
            Alias("spot_dodge", "shield_loop");
            Alias("roll", "dash");
            Alias("airdash_forward", "jump_midair");
            Alias("helpless", "fall_loop");
            Alias("hurt", "stand");
            Alias("tech", "land_light");
            Alias("tech_roll", "roll");
            Alias("crash_loop", "land_heavy");
            Alias("crash_attack", "tilt_down");
            Alias("crash_attack", "jab1");
            Alias("ledge_attack", "tilt_forward");
            Alias("ledge_attack", "jab1");
            Alias("ledge_attack", "stand");
            Alias("hang", "jump_in");
            Alias("climbup", "land_light");
            Alias("rollup", "roll");
            Alias("intro", "emote");
            Alias("emote", "stand");

            if (!spec.Animations.ContainsKey("grab"))
            {
                var srcGrab = spec.Animations.TryGetValue("tilt_forward", out var tf) ? tf
                    : (spec.Animations.TryGetValue("jab1", out var jb) ? jb
                    : (spec.Animations.TryGetValue("stand", out var st) ? st : null));
                if (srcGrab != null)
                {
                    var grab = new PortedCharAnim { Name = "grab" };
                    grab.Frames.AddRange(srcGrab.Frames.Take(3));
                    grab.Grabboxes.Add(new PortedCharBox(0, 2, 12, -62, 46, 48, 0, 0, 0, 0, 0));
                    spec.Animations["grab"] = grab;
                }
            }
            Alias("throw_forward", "tilt_forward");
            Alias("throw_forward", "jab1");
            Alias("throw_back", "aerial_back");
            Alias("throw_back", "jab1");
            Alias("throw_up", "tilt_up");
            Alias("throw_up", "jab1");
            Alias("throw_down", "tilt_down");
            Alias("throw_down", "jab1");
            Alias("crouch_attack", "tilt_down");
            Alias("crouch_attack", "jab1");
        }

        private static readonly Regex SetColorSlotExprRegex = new(@"set_color_profile_slot\s*\(\s*([^,]+)\s*,\s*(\d+)\s*,\s*(\d+)\s*,\s*(\d+)\s*,\s*(\d+)\s*\)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex SetColorRangeRegex = new(@"set_color_profile_slot_range\s*\(\s*(\d+)\s*,\s*(\d+)\s*,\s*(\d+)\s*,\s*(\d+)\s*\)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex PalVarAssignRegex = new(@"(?:var\s+)?([A-Za-z_]\w*)\s*=\s*(\d+)\s*;", RegexOptions.Compiled);
        private static readonly Regex PalVarIncRegex = new(@"([A-Za-z_]\w*)\s*\+\+", RegexOptions.Compiled);
        private static readonly Regex CaseZeroRegex = new(@"case\s+0\s*:(?<body>[\s\S]*?)(?:break\s*;|case\s+\d+\s*:|default\s*:)", RegexOptions.Compiled);
        private static readonly Regex CurColorAssignRegex = new(@"cur_colors\s*\[\s*(\d+)\s*\]\s*=\s*\[\s*(\d+)\s*,\s*(\d+)\s*,\s*(\d+)\s*\]", RegexOptions.Compiled);

        private static Dictionary<int, (int R, int G, int B)> ParseInitShaderAlt0Overrides(string text)
        {
            var result = new Dictionary<int, (int R, int G, int B)>();
            text = StripComments(text);
            var m = CaseZeroRegex.Match(text);
            if (!m.Success)
                return result;
            var body = m.Groups["body"].Value;
            foreach (Match cm in CurColorAssignRegex.Matches(body))
            {
                var slot = int.Parse(cm.Groups[1].Value, CultureInfo.InvariantCulture);
                if (slot >= 0 && slot < 8)
                {
                    result[slot] = (
                        Math.Clamp(int.Parse(cm.Groups[2].Value, CultureInfo.InvariantCulture), 0, 255),
                        Math.Clamp(int.Parse(cm.Groups[3].Value, CultureInfo.InvariantCulture), 0, 255),
                        Math.Clamp(int.Parse(cm.Groups[4].Value, CultureInfo.InvariantCulture), 0, 255));
                }
            }
            return result;
        }

        private static void ParseColorsGml(
            string text,
            List<PortedCharCostume> costumes,
            Dictionary<int, (int R, int G, int B)> alt0Overrides,
            List<(int R, int G, int B)> baseSlotsOut,
            Dictionary<int, (int H, int S, int V)> rangesOut)
        {
            text = StripComments(text);
            foreach (Match rm in SetColorRangeRegex.Matches(text))
            {
                var slot = int.Parse(rm.Groups[1].Value, CultureInfo.InvariantCulture);
                var h = int.Parse(rm.Groups[2].Value, CultureInfo.InvariantCulture);
                var s = int.Parse(rm.Groups[3].Value, CultureInfo.InvariantCulture);
                var v = int.Parse(rm.Groups[4].Value, CultureInfo.InvariantCulture);
                rangesOut[slot] = (h, s, v);
            }

            var bySlot = new Dictionary<int, Dictionary<int, (int R, int G, int B)>>();
            var vars = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var rawLine in text.Split('\n'))
            {
                var line = rawLine.Trim();
                if (line.Length == 0) continue;

                var va = PalVarAssignRegex.Match(line);
                if (va.Success && !line.Contains("set_color_profile_slot"))
                    vars[va.Groups[1].Value] = int.Parse(va.Groups[2].Value, CultureInfo.InvariantCulture);

                foreach (Match vi in PalVarIncRegex.Matches(line))
                {
                    var vn = vi.Groups[1].Value;
                    vars[vn] = vars.TryGetValue(vn, out var cur) ? cur + 1 : 1;
                }

                var m = SetColorSlotExprRegex.Match(line);
                if (!m.Success) continue;
                var altExpr = m.Groups[1].Value.Trim();
                int alt;
                if (int.TryParse(altExpr, NumberStyles.Integer, CultureInfo.InvariantCulture, out var litAlt))
                    alt = litAlt;
                else if (vars.TryGetValue(altExpr, out var varAlt))
                    alt = varAlt;
                else
                    continue;

                var slot = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
                var r = int.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture);
                var g = int.Parse(m.Groups[4].Value, CultureInfo.InvariantCulture);
                var b = int.Parse(m.Groups[5].Value, CultureInfo.InvariantCulture);
                if (r > 255 || g > 255 || b > 255) continue;

                if (!bySlot.TryGetValue(alt, out var slotMap))
                {
                    slotMap = new Dictionary<int, (int, int, int)>();
                    bySlot[alt] = slotMap;
                }
                slotMap[slot] = (Math.Clamp(r, 0, 255), Math.Clamp(g, 0, 255), Math.Clamp(b, 0, 255));
            }
            if (!bySlot.TryGetValue(0, out var baseMap) || baseMap.Count == 0)
                return;

            var maxSlot = baseMap.Keys.Max();
            for (var s = 0; s <= maxSlot; s++)
                baseSlotsOut.Add(baseMap.TryGetValue(s, out var col) ? col : (-1, -1, -1));

            costumes.Add(new PortedCharCostume()); // Base costume 0
            foreach (var (altIdx, dstMap) in bySlot.Where(kv => kv.Key > 0).OrderBy(kv => kv.Key).Take(8))
            {
                var c = new PortedCharCostume();
                foreach (var (slot, (dr, dg, db)) in dstMap.OrderBy(kv => kv.Key))
                {
                    if (slot < 0 || slot >= 8 || !baseMap.TryGetValue(slot, out var srcCol))
                        continue;
                    var (sr, sg, sb) = alt0Overrides.TryGetValue(slot, out var ovCol) ? ovCol : srcCol;
                    if (sr == dr && sg == dg && sb == db) continue;
                    c.SrcColors.Add((sr << 16) | (sg << 8) | sb);
                    c.DstColors.Add((dr << 16) | (dg << 8) | db);
                }
                costumes.Add(c);
            }
        }

        private static List<(Color Src, Color Dst, int HTol, int STol, int VTol)> BuildBaseRemapList(
            List<(int R, int G, int B)> baseSlots,
            Dictionary<int, (int H, int S, int V)> slotRanges,
            Dictionary<int, (int R, int G, int B)> alt0Overrides)
        {
            var list = new List<(Color, Color, int, int, int)>();
            foreach (var (slot, (tr, tg, tb)) in alt0Overrides)
            {
                if (slot < 0 || slot >= baseSlots.Count) continue;
                var (sr, sg, sb) = baseSlots[slot];
                if (sr < 0) continue;
                if (sr == tr && sg == tg && sb == tb) continue;
                var (ht, st, vt) = slotRanges.TryGetValue(slot, out var rng) ? rng : (14, 24, 48);
                list.Add((Color.FromArgb(sr, sg, sb), Color.FromArgb(tr, tg, tb), ht, st, vt));
            }
            return list;
        }

        private static void BakeBasePaletteRemap(
            PortedCharacterSpec spec,
            IReadOnlyList<(Color Src, Color Dst, int HTol, int STol, int VTol)> remaps)
        {
            var touched = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            void RemapIfNeeded(string? path)
            {
                if (string.IsNullOrWhiteSpace(path) || !File.Exists(path) || !touched.Add(path))
                    return;
                ApplyRoaHsvRemap(path, remaps);
            }

            foreach (var anim in spec.Animations.Values)
            {
                foreach (var fr in anim.Frames)
                    RemapIfNeeded(fr.PngPath);
            }
            foreach (var proj in spec.Projectiles)
            {
                foreach (var fr in proj.Frames)
                    RemapIfNeeded(fr.PngPath);
            }
            RemapIfNeeded(spec.CharSelectPngPath);
            RemapIfNeeded(spec.SelectPngPath);
            RemapIfNeeded(spec.StockPngPath);
        }

        public static void ApplyRoaHsvRemap(
            string pngPath,
            IReadOnlyList<(Color Src, Color Dst, int HTol, int STol, int VTol)> remaps)
        {
            var srcTriples = remaps.Select(r =>
            {
                RgbToGmHsv(r.Src.R, r.Src.G, r.Src.B, out var sh, out var ss, out var sv);
                RgbToGmHsv(r.Dst.R, r.Dst.G, r.Dst.B, out var dh, out var ds, out var dv);
                return (r.Src, r.Dst, sh, ss, sv, dh, ds, dv, r.HTol, r.STol, r.VTol);
            }).ToArray();

            byte[]? pngBytes = null;
            using (var bmp = new Bitmap(pngPath))
            {
                using var work = new Bitmap(bmp.Width, bmp.Height, PixelFormat.Format32bppArgb);
                using (var g = Graphics.FromImage(work))
                    g.DrawImageUnscaled(bmp, 0, 0);

                var bd = work.LockBits(new Rectangle(0, 0, work.Width, work.Height), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
                try
                {
                    var total = Math.Abs(bd.Stride) * work.Height;
                    var buf = new byte[total];
                    System.Runtime.InteropServices.Marshal.Copy(bd.Scan0, buf, 0, total);
                    for (var y = 0; y < work.Height; y++)
                    {
                        var row = y * bd.Stride;
                        for (var x = 0; x < work.Width; x++)
                        {
                            var idx = row + x * 4;
                            var a = buf[idx + 3];
                            if (a <= 8) continue;
                            var b = buf[idx];
                            var gr = buf[idx + 1];
                            var r = buf[idx + 2];
                            RgbToGmHsv(r, gr, b, out var ph, out var ps, out var pv);

                            for (var ri = 0; ri < srcTriples.Length; ri++)
                            {
                                var t = srcTriples[ri];
                                var dh = Math.Abs(ph - t.sh);
                                if (dh > 128) dh = 255 - dh;
                                var sTol = Math.Min(255.0, t.STol * 2.55);
                                var vTol = Math.Min(255.0, t.VTol * 2.55);
                                var hueMatch = t.ss <= 10 ? ps <= sTol + 12 : dh <= Math.Max(4, t.HTol);
                                if (!hueMatch) continue;
                                if (Math.Abs(ps - t.ss) > sTol + 18) continue;
                                if (Math.Abs(pv - t.sv) > vTol + 24) continue;

                                var vScale = t.sv > 0 ? pv / (double)t.sv : 1.0;
                                var nv = Math.Clamp((int)Math.Round(t.dv * vScale), 0, 255);
                                GmHsvToRgb(t.dh, t.ds, nv, out var nr, out var ng, out var nb);
                                buf[idx] = (byte)nb;
                                buf[idx + 1] = (byte)ng;
                                buf[idx + 2] = (byte)nr;
                                break;
                            }
                        }
                    }
                    System.Runtime.InteropServices.Marshal.Copy(buf, 0, bd.Scan0, total);
                }
                finally
                {
                    work.UnlockBits(bd);
                }
                using var ms = new MemoryStream();
                work.Save(ms, ImageFormat.Png);
                pngBytes = ms.ToArray();
            }
            if (pngBytes != null)
                File.WriteAllBytes(pngPath, pngBytes);
        }

        private static void RgbToGmHsv(int r, int g, int b, out int h, out int s, out int v)
        {
            var max = Math.Max(r, Math.Max(g, b));
            var min = Math.Min(r, Math.Min(g, b));
            v = max;
            var d = max - min;
            s = max == 0 ? 0 : (int)Math.Round(255.0 * d / max);
            if (d == 0) { h = 0; return; }
            double hf;
            if (max == r) hf = ((g - b) / (double)d) % 6.0;
            else if (max == g) hf = (b - r) / (double)d + 2.0;
            else hf = (r - g) / (double)d + 4.0;
            hf *= 255.0 / 6.0;
            if (hf < 0) hf += 255.0;
            h = ((int)Math.Round(hf)) % 256;
        }

        private static void GmHsvToRgb(int h, int s, int v, out int r, out int g, out int b)
        {
            if (s <= 0) { r = g = b = v; return; }
            var hf = (h % 256) / 255.0 * 6.0;
            var i = (int)Math.Floor(hf);
            var f = hf - i;
            var sf = s / 255.0;
            var vf = v;
            var p = (int)Math.Round(vf * (1.0 - sf));
            var q = (int)Math.Round(vf * (1.0 - sf * f));
            var t = (int)Math.Round(vf * (1.0 - sf * (1.0 - f)));
            switch (i % 6)
            {
                case 0: r = v; g = t; b = p; break;
                case 1: r = q; g = v; b = p; break;
                case 2: r = p; g = v; b = t; break;
                case 3: r = p; g = q; b = v; break;
                case 4: r = t; g = p; b = v; break;
                default: r = v; g = p; b = q; break;
            }
        }

        public static void AddDefaultHueCostumes(List<PortedCharCostume> costumes)
        {
            costumes.Add(new PortedCharCostume());
            int[] hues = { 45, 110, 185, 255, 310 };
            foreach (var h in hues)
                costumes.Add(new PortedCharCostume { Hue = h, Saturation = 10, Contrast = 5 });
        }

        private static void ConvertWorkshopSfx(
            string charDir,
            HashSet<string> sfxRefs,
            Dictionary<string, string> wavOut)
        {
            var soundsDir = Path.Combine(charDir, "sounds");
            if (!Directory.Exists(soundsDir))
                return;
            var ffmpeg = AppPaths.FfmpegExe;
            if (string.IsNullOrWhiteSpace(ffmpeg) || !File.Exists(ffmpeg))
                return;

            var cacheDir = Path.Combine(ManagerTemp.Root, "roa-char-sfx-v1");
            Directory.CreateDirectory(cacheDir);

            var files = new List<string>();
            void TryAddSoundFile(string path)
            {
                if (File.Exists(path) && !files.Contains(path, StringComparer.OrdinalIgnoreCase))
                    files.Add(path);
            }
            foreach (var r in sfxRefs.Take(24))
            {
                TryAddSoundFile(Path.Combine(soundsDir, r + ".ogg"));
                TryAddSoundFile(Path.Combine(soundsDir, r + ".wav"));
            }
            if (files.Count < 16)
            {
                foreach (var ext in new[] { "*.ogg", "*.wav" })
                {
                    foreach (var f in Directory.GetFiles(soundsDir, ext, SearchOption.TopDirectoryOnly))
                    {
                        if (files.Count >= 24) break;
                        var bn = Path.GetFileNameWithoutExtension(f);
                        if (bn.StartsWith("sfx_", StringComparison.OrdinalIgnoreCase)
                            || bn.Contains("jump", StringComparison.OrdinalIgnoreCase)
                            || bn.Contains("land", StringComparison.OrdinalIgnoreCase)
                            || bn.Contains("hit", StringComparison.OrdinalIgnoreCase)
                            || bn.Contains("hurt", StringComparison.OrdinalIgnoreCase)
                            || bn.Contains("dash", StringComparison.OrdinalIgnoreCase)
                            || bn.Contains("attack", StringComparison.OrdinalIgnoreCase)
                            || bn.Contains("swing", StringComparison.OrdinalIgnoreCase)
                            || bn.Contains("whoosh", StringComparison.OrdinalIgnoreCase))
                        {
                            TryAddSoundFile(f);
                        }
                    }
                }
            }

            foreach (var src in files)
            {
                var name = Path.GetFileNameWithoutExtension(src);
                var fi = new FileInfo(src);
                var key = Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes($"{src}|{fi.Length}|{fi.LastWriteTimeUtc.Ticks}")))[..16];
                var wavPath = Path.Combine(cacheDir, key + ".wav");
                if (!File.Exists(wavPath))
                {
                    var tmp = Path.Combine(cacheDir, key + ".tmp.wav");
                    var psi = new ProcessStartInfo
                    {
                        FileName = ffmpeg,
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardError = true,
                        RedirectStandardOutput = true
                    };
                    psi.ArgumentList.Add("-y");
                    psi.ArgumentList.Add("-i");
                    psi.ArgumentList.Add(src);
                    psi.ArgumentList.Add("-ac");
                    psi.ArgumentList.Add("1");
                    psi.ArgumentList.Add("-ar");
                    psi.ArgumentList.Add("22050");
                    psi.ArgumentList.Add("-sample_fmt");
                    psi.ArgumentList.Add("s16");
                    psi.ArgumentList.Add(tmp);
                    using var proc = Process.Start(psi);
                    if (proc != null)
                    {
                        proc.WaitForExit(8000);
                        if (proc.ExitCode == 0 && File.Exists(tmp))
                        {
                            try { File.Move(tmp, wavPath, overwrite: true); } catch { }
                        }
                        else
                        {
                            try { File.Delete(tmp); } catch { }
                        }
                    }
                }
                if (File.Exists(wavPath))
                    wavOut[name] = wavPath;
            }
        }

        private static void GenerateUiArt(
            string charDir,
            Dictionary<string, (string Path, int Frames)> spriteFiles,
            PortedCharacterSpec spec,
            string procDir)
        {
            var uiDir = Path.Combine(procDir, "ui");
            Directory.CreateDirectory(uiDir);

            // Portrait (charselect)
            var csPath = Path.Combine(uiDir, "charselect.png");
            string? srcPortrait = new[]
            {
                Path.Combine(charDir, "sprites", "charselect.png"),
                Path.Combine(charDir, "sprites", "portrait.png"),
                Path.Combine(charDir, "preview.png")
            }.FirstOrDefault(File.Exists);

            if (srcPortrait != null)
            {
                ResizeNearest(srcPortrait, csPath, 192, 192);
                spec.CharSelectPngPath = csPath;
            }
            else if (spec.Animations.TryGetValue("stand", out var stand) && stand.Frames.Count > 0)
            {
                ResizeNearest(stand.Frames[0].PngPath, csPath, 160, 160);
                spec.CharSelectPngPath = csPath;
            }

            // Select icon (select)
            var selPath = Path.Combine(uiDir, "select.png");
            if (spriteFiles.TryGetValue("icon", out var iconSf) || spriteFiles.TryGetValue("css_icon", out iconSf))
            {
                var frames = SliceStripPng(iconSf.Path, iconSf.Frames, uiDir, "icon_slice", null, null, 32, false, 1);
                if (frames.Count > 0)
                {
                    ResizeNearest(frames[0].PngPath, selPath, 54, 48);
                    spec.SelectPngPath = selPath;
                }
            }
            if (spec.SelectPngPath == null && spec.CharSelectPngPath != null)
            {
                ResizeNearest(spec.CharSelectPngPath, selPath, 54, 48);
                spec.SelectPngPath = selPath;
            }

            // Stock icon
            var stockPath = Path.Combine(uiDir, "stock.png");
            if (spec.SelectPngPath != null)
            {
                ResizeNearest(spec.SelectPngPath, stockPath, 28, 28);
                spec.StockPngPath = stockPath;
            }
        }

        public static List<PortedCharFrame> SliceStripPng(
            string stripPngPath,
            int frameCount,
            string outDir,
            string tag,
            double? originX,
            double? originY,
            int defaultFootOffset,
            bool centerIfNoOffset,
            int ticksPerFrame)
        {
            var list = new List<PortedCharFrame>();
            if (!File.Exists(stripPngPath))
                return list;

            using var src = new Bitmap(stripPngPath);
            var fc = Math.Max(1, frameCount);
            var fw = Math.Max(1, src.Width / fc);
            var fh = src.Height;
            var ox = originX ?? fw * 0.5;
            var oy = originY ?? (centerIfNoOffset ? fh * 0.5 : Math.Min(fh, defaultFootOffset));

            for (var i = 0; i < fc; i++)
            {
                var framePath = Path.Combine(outDir, $"{tag}_{i}.png");
                using var frame = new Bitmap(fw, fh, PixelFormat.Format32bppArgb);
                using (var g = Graphics.FromImage(frame))
                {
                    g.Clear(Color.Transparent);
                    g.DrawImage(src, new Rectangle(0, 0, fw, fh), new Rectangle(i * fw, 0, fw, fh), GraphicsUnit.Pixel);
                }
                // Crop transparent borders while adjusting originX/originY accurately
                var rect = FindOpaqueBounds(frame);
                if (rect.Width > 0 && rect.Height > 0)
                {
                    using var cropped = frame.Clone(rect, PixelFormat.Format32bppArgb);
                    cropped.Save(framePath, ImageFormat.Png);
                    list.Add(new PortedCharFrame(framePath, ox - rect.X, oy - rect.Y, ticksPerFrame));
                }
                else
                {
                    using var blank = new Bitmap(1, 1, PixelFormat.Format32bppArgb);
                    blank.Save(framePath, ImageFormat.Png);
                    list.Add(new PortedCharFrame(framePath, 0, 0, ticksPerFrame));
                }
            }
            return list;
        }

        public static void ResizeNearest(string srcPath, string dstPath, int maxW, int maxH)
        {
            using var src = new Bitmap(srcPath);
            var ratio = Math.Min(maxW / (double)Math.Max(1, src.Width), maxH / (double)Math.Max(1, src.Height));
            var nw = Math.Max(1, (int)Math.Round(src.Width * ratio));
            var nh = Math.Max(1, (int)Math.Round(src.Height * ratio));
            using var dst = new Bitmap(maxW, maxH, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(dst))
            {
                g.Clear(Color.Transparent);
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(src, (maxW - nw) / 2, (maxH - nh) / 2, nw, nh);
            }
            dst.Save(dstPath, ImageFormat.Png);
        }

        private static Rectangle FindOpaqueBounds(Bitmap bmp)
        {
            int minX = bmp.Width, minY = bmp.Height, maxX = -1, maxY = -1;
            var bd = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                var stride = bd.Stride;
                var buf = new byte[stride * bmp.Height];
                System.Runtime.InteropServices.Marshal.Copy(bd.Scan0, buf, 0, buf.Length);
                for (var y = 0; y < bmp.Height; y++)
                {
                    var row = y * stride;
                    for (var x = 0; x < bmp.Width; x++)
                    {
                        if (buf[row + x * 4 + 3] > 8)
                        {
                            if (x < minX) minX = x;
                            if (x > maxX) maxX = x;
                            if (y < minY) minY = y;
                            if (y > maxY) maxY = y;
                        }
                    }
                }
            }
            finally
            {
                bmp.UnlockBits(bd);
            }
            if (maxX < minX || maxY < minY)
                return Rectangle.Empty;
            return new Rectangle(minX, minY, maxX - minX + 1, maxY - minY + 1);
        }

        private static string StripComments(string s)
        {
            s = Regex.Replace(s, @"/\*.*?\*/", "", RegexOptions.Singleline);
            return Regex.Replace(s, @"//[^\r\n]*", "");
        }
    }
}
