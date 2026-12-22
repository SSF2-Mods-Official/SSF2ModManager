using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SSF2ModManager.Services.StagePorting;

namespace SSF2ModManager.Services.CharacterPorting
{
    /// <summary>
    /// Extracts all 18 vanilla Rivals of Aether characters from <c>data.win</c>
    /// into <see cref="PortedCharacterSpec"/>.
    /// </summary>
    public static class RoaVanillaCharacterExtractor
    {
        public sealed record VanillaCharDef(
            string Key,
            string DisplayName,
            string SpritePrefix,
            int PortraitFrame,
            int Weight,
            double NormXSpeed,
            double MaxXSpeed,
            double JumpSpeed,
            double Gravity,
            int MaxJump,
            string? NspecProjSprite = null,
            string? FspecProjSprite = null,
            string Description = "");

        public static readonly VanillaCharDef[] Catalog =
        {
            new("zetterburn", "Zetterburn", "zet", 1, 100, 3.6, 10.5, 15.0, 0.88, 1, "zet_fireball", null, "The Fire's Roar from Rivals of Aether."),
            new("orcane", "Orcane", "orca", 2, 98, 3.8, 11.2, 14.8, 0.84, 1, "orca_droplet", null, "The Puddle Jumper from Rivals of Aether."),
            new("wrastor", "Wrastor", "bird", 3, 78, 3.7, 10.8, 14.2, 0.72, 3, "bird_slipstream", null, "The Wind's Fury from Rivals of Aether."),
            new("kragg", "Kragg", "bug", 4, 122, 3.1, 8.8, 13.8, 0.92, 1, "bug_rock_idle", null, "The Earth's Bastion from Rivals of Aether."),
            new("forsburn", "Forsburn", "smoke", 5, 96, 3.7, 11.0, 15.2, 0.84, 1, null, null, "The Exiled Flame from Rivals of Aether."),
            new("maypul", "Maypul", "fer", 6, 84, 4.4, 12.8, 15.6, 0.88, 1, "fer_seed", null, "The Sylvan Watcher from Rivals of Aether."),
            new("absa", "Absa", "goat", 7, 86, 3.3, 9.6, 14.4, 0.74, 1, "goat_cloud_idle", null, "The Storm Architect from Rivals of Aether."),
            new("etalus", "Etalus", "bear", 8, 126, 3.0, 9.5, 14.2, 0.94, 1, null, "bear_icicle", "The Glacier's Might from Rivals of Aether."),
            new("ori", "Ori and Sein", "rag", 9, 82, 4.3, 12.4, 15.4, 0.86, 1, "rag_spirit_ball", null, "Guest fighter from Ori and the Blind Forest."),
            new("ranno", "Ranno", "poet", 10, 92, 3.9, 10.6, 15.5, 0.88, 1, "poet_needle", null, "The Poisonous Pacifist from Rivals of Aether."),
            new("clairen", "Clairen", "sword", 11, 96, 3.8, 11.4, 15.0, 0.85, 1, null, null, "The Flame's Salvation from Rivals of Aether."),
            new("sylvanos", "Sylvanos", "wolf", 12, 114, 3.6, 10.8, 14.4, 0.90, 1, "wolf_plant_proj", null, "The Heart of the Forest from Rivals of Aether."),
            new("elliana", "Elliana", "nerd", 13, 116, 3.0, 9.0, 13.6, 0.82, 2, "steam_bomb_proj_spr", null, "The Aerial Machinist from Rivals of Aether."),
            new("shovelknight", "Shovel Knight", "brad", 14, 108, 3.4, 9.8, 14.5, 0.88, 1, null, null, "Guest fighter from Shovel Knight."),
            new("mollo", "Mollo", "moth", 15, 92, 3.5, 10.2, 14.6, 0.82, 1, "moth_bomb_spr", null, "The Explosive Revolutionary from Rivals of Aether."),
            new("hodan", "Hodan", "jock", 16, 112, 3.4, 9.9, 14.6, 0.89, 1, "jock_sweat_proj", null, "The Hot Spring Brawler from Rivals of Aether."),
            new("pomme", "Pomme", "mouse", 17, 86, 3.7, 10.8, 14.6, 0.78, 1, "mouse_note_proj", null, "The Star Idol from Rivals of Aether."),
            new("olympia", "Olympia", "stinky", 18, 104, 3.8, 10.6, 14.8, 0.90, 1, "stinky_gem_proj", null, "The Amethyst Fist from Rivals of Aether.")
        };

        private static readonly (string[] Suffixes, string FrayAnim, int Ticks)[] AnimMapping =
        {
            (new[] { "idle_new", "idle" }, "stand", 3),
            (new[] { "walk_new", "walk" }, "walk_loop", 2),
            (new[] { "run", "dash" }, "run", 2),
            (new[] { "dashstart" }, "dash", 2),
            (new[] { "dashturn", "turn" }, "skid", 2),
            (new[] { "jump", "startjump" }, "jump_in", 2),
            (new[] { "djump" }, "jump_midair", 2),
            (new[] { "crouch_loop", "crouch" }, "crouch_loop", 3),
            (new[] { "land", "waveland" }, "land_light", 2),
            (new[] { "airdodge" }, "airdash_forward", 2),
            (new[] { "roll_forward", "dodge" }, "roll", 2),
            (new[] { "tech" }, "tech", 2),
            (new[] { "pratfall" }, "helpless", 3),
            (new[] { "bighurt", "smallhurt", "hurtground" }, "hurt", 2),
            (new[] { "taunt" }, "emote", 2),
            (new[] { "jab", "jab1" }, "jab1", 2),
            (new[] { "ftilt" }, "tilt_forward", 2),
            (new[] { "utilt" }, "tilt_up", 2),
            (new[] { "dtilt" }, "tilt_down", 2),
            (new[] { "dattack" }, "dash_attack", 2),
            (new[] { "fsmash", "fstrong" }, "strong_forward_attack", 2),
            (new[] { "usmash", "ustrong" }, "strong_up_attack", 2),
            (new[] { "dsmash", "dstrong" }, "strong_down_attack", 2),
            (new[] { "nair" }, "aerial_neutral", 2),
            (new[] { "fair" }, "aerial_forward", 2),
            (new[] { "bair" }, "aerial_back", 2),
            (new[] { "uair" }, "aerial_up", 2),
            (new[] { "dair" }, "aerial_down", 2),
            (new[] { "nspecial" }, "special_neutral", 2),
            (new[] { "nspecial_air" }, "special_neutral_air", 2),
            (new[] { "fspecial" }, "special_side", 2),
            (new[] { "fspecial_air" }, "special_side_air", 2),
            (new[] { "uspecial" }, "special_up", 2),
            (new[] { "uspecial_air" }, "special_up_air", 2),
            (new[] { "dspecial" }, "special_down", 2),
            (new[] { "dspecial_air" }, "special_down_air", 2)
        };

        public static List<RoaWorkshopCharacterInfo> ScanVanillaCharacters(
            string? shellRoot = null,
            string? customWorkshopRoot = null)
        {
            var list = new List<RoaWorkshopCharacterInfo>();
            var roaDir = RoaDataWinReader.FindRoaInstallDirectory(customWorkshopRoot);
            if (string.IsNullOrWhiteSpace(roaDir))
                return list;
            var dataWin = Path.Combine(roaDir, "data.win");
            if (!File.Exists(dataWin))
                return list;

            var installedIds = RoaCharacterScanner.LoadInstalledRoaCharacterIds(shellRoot);
            var previewDir = Path.Combine(ManagerTemp.Root, "roa-vanilla-char-previews");
            Directory.CreateDirectory(previewDir);

            using var reader = new RoaDataWinReader(dataWin);
            foreach (var def in Catalog)
            {
                if (!reader.HasSprite(def.SpritePrefix + "_idle") && !reader.HasSprite(def.SpritePrefix + "_idle_new"))
                    continue;

                var previewPath = Path.Combine(previewDir, def.Key + ".png");
                if (!File.Exists(previewPath))
                {
                    if (!reader.ExportSpriteFramePng("large_portraits_spr", def.PortraitFrame, previewPath))
                    {
                        var idleSpr = reader.HasSprite(def.SpritePrefix + "_idle_new")
                            ? def.SpritePrefix + "_idle_new"
                            : def.SpritePrefix + "_idle";
                        reader.ExportSpriteFramePng(idleSpr, 0, previewPath);
                    }
                }

                list.Add(new RoaWorkshopCharacterInfo
                {
                    WorkshopId = "vanilla:" + def.Key,
                    FolderPath = "vanilla:" + def.Key,
                    Name = def.DisplayName,
                    Author = "Dan Fornace (Vanilla RoA)",
                    Description = def.Description,
                    PreviewPath = File.Exists(previewPath) ? previewPath : null,
                    IsVanilla = true,
                    IsAlreadyInstalled = installedIds.Contains("vanilla:" + def.Key) || installedIds.Contains(def.DisplayName)
                });
            }
            return list;
        }

        public static PortedCharacterSpec ExtractCharacter(
            string vanillaSourceId,
            string workDir,
            string? displayNameOverride = null,
            string? customWorkshopRoot = null)
        {
            var key = vanillaSourceId.StartsWith("vanilla:", StringComparison.OrdinalIgnoreCase)
                ? vanillaSourceId["vanilla:".Length..]
                : vanillaSourceId;
            var def = Catalog.FirstOrDefault(d => d.Key.Equals(key, StringComparison.OrdinalIgnoreCase))
                ?? throw new InvalidOperationException($"Unknown vanilla RoA character '{key}'.");

            var roaDir = RoaDataWinReader.FindRoaInstallDirectory(customWorkshopRoot)
                ?? throw new DirectoryNotFoundException("Rivals of Aether Steam installation (data.win) was not found.");

            using var reader = new RoaDataWinReader(Path.Combine(roaDir, "data.win"));
            var procDir = Path.Combine(workDir, "roa_vanilla_char_proc");
            Directory.CreateDirectory(procDir);

            var displayName = !string.IsNullOrWhiteSpace(displayNameOverride) ? displayNameOverride!.Trim() : def.DisplayName;
            var spec = new PortedCharacterSpec
            {
                SourceId = CrusadeStageParser.SanitizeId(displayName),
                DisplayName = displayName,
                Author = "Dan Fornace (Vanilla RoA)",
                Description = def.Description,
                RoaWorkshopId = "vanilla:" + def.Key,
                IsVanilla = true,
                Scale = 1.75
            };

            spec.Stats.Weight = def.Weight;
            spec.Stats.NormXSpeed = def.NormXSpeed;
            spec.Stats.MaxXSpeed = def.MaxXSpeed;
            spec.Stats.JumpSpeed = def.JumpSpeed;
            spec.Stats.Gravity = def.Gravity;
            spec.Stats.MaxJump = def.MaxJump;

            foreach (var (suffixes, frayAnim, ticks) in AnimMapping)
            {
                if (spec.Animations.ContainsKey(frayAnim))
                    continue;
                string? sprName = suffixes
                    .Select(s => def.SpritePrefix + "_" + s)
                    .FirstOrDefault(reader.HasSprite);
                if (sprName == null)
                    continue;

                var stripPath = Path.Combine(procDir, sprName + "_strip.png");
                if (!reader.ExportSpriteStripPng(sprName, stripPath, out var fc, out _, out _, out var ox, out var oy))
                    continue;

                var frames = RoaCharacterParser.SliceStripPng(stripPath, fc, procDir, frayAnim, ox, oy, 48, false, ticks);
                if (frames.Count == 0)
                    continue;

                var anim = new PortedCharAnim { Name = frayAnim };
                anim.Frames.AddRange(frames);
                AttachDefaultHitboxAndImpulse(frayAnim, anim, spec.Scale);
                spec.Animations[frayAnim] = anim;
            }

            // Air specials fallback to ground specials
            foreach (var (gAnim, aAnim) in new[]
            {
                ("special_neutral", "special_neutral_air"),
                ("special_side", "special_side_air"),
                ("special_up", "special_up_air"),
                ("special_down", "special_down_air")
            })
            {
                if (!spec.Animations.ContainsKey(aAnim) && spec.Animations.TryGetValue(gAnim, out var ga))
                {
                    var clone = new PortedCharAnim
                    {
                        Name = aAnim,
                        Impulse = ga.Impulse,
                        FireProjectileSlot = ga.FireProjectileSlot,
                        FireProjectileTick = ga.FireProjectileTick
                    };
                    clone.Frames.AddRange(ga.Frames);
                    clone.Hitboxes.AddRange(ga.Hitboxes);
                    spec.Animations[aAnim] = clone;
                }
            }

            // Optional projectiles
            void AddProj(string? sprName, string slot, string linkage, double vx, double vy)
            {
                if (string.IsNullOrWhiteSpace(sprName) || !reader.HasSprite(sprName))
                    return;
                var strip = Path.Combine(procDir, sprName + "_proj.png");
                if (!reader.ExportSpriteStripPng(sprName, strip, out var fc, out var fw, out var fh, out var ox, out var oy))
                    return;
                var p = new PortedCharProjectile
                {
                    Slot = slot,
                    LinkageId = linkage,
                    AnimName = "proj_" + slot,
                    Width = Math.Clamp(fw * 1.4, 16, 64),
                    Height = Math.Clamp(fh * 1.4, 16, 64),
                    XSpeed = vx,
                    YSpeed = vy,
                    Lifetime = 90
                };
                p.Frames.AddRange(RoaCharacterParser.SliceStripPng(strip, fc, procDir, "proj_" + slot, ox, oy, fh / 2, true, 2));
                spec.Projectiles.Add(p);

                var trigAnim = slot == "nspec" ? "special_neutral" : "special_side";
                if (spec.Animations.TryGetValue(trigAnim, out var sa))
                {
                    sa.FireProjectileSlot = slot;
                    sa.FireProjectileTick = Math.Min(2, Math.Max(0, sa.Frames.Count - 1));
                }
            }

            AddProj(def.NspecProjSprite, "nspec", "NeutralSpecialProjectile", 9.0, 0.0);
            AddProj(def.FspecProjSprite, "fspec", "SideSpecialProjectile", 10.0, -1.5);

            RoaCharacterParser.SynthesizeSmashStates(spec);
            RoaCharacterParser.AddDefaultHueCostumes(spec.Costumes);

            // UI portraits from large_portraits_spr
            var uiDir = Path.Combine(procDir, "ui");
            Directory.CreateDirectory(uiDir);
            var rawPortrait = Path.Combine(uiDir, "raw_portrait.png");
            if (reader.ExportSpriteFramePng("large_portraits_spr", def.PortraitFrame, rawPortrait))
            {
                var csPath = Path.Combine(uiDir, "charselect.png");
                RoaCharacterParser.ResizeNearest(rawPortrait, csPath, 192, 192);
                spec.CharSelectPngPath = csPath;
            }
            if (spec.Animations.TryGetValue("stand", out var stand) && stand.Frames.Count > 0)
            {
                var selPath = Path.Combine(uiDir, "select.png");
                var stockPath = Path.Combine(uiDir, "stock.png");
                RoaCharacterParser.ResizeNearest(stand.Frames[0].PngPath, selPath, 54, 48);
                RoaCharacterParser.ResizeNearest(stand.Frames[0].PngPath, stockPath, 28, 28);
                spec.SelectPngPath = selPath;
                spec.StockPngPath = stockPath;
            }

            // Clean raw neon-green shader-mask pixels on vanilla sprites
            var neonGreenRemap = new[]
            {
                (System.Drawing.Color.FromArgb(0, 255, 0), System.Drawing.Color.FromArgb(245, 245, 245), 14, 24, 48)
            };
            var touched = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var anim in spec.Animations.Values)
            {
                foreach (var fr in anim.Frames)
                {
                    if (File.Exists(fr.PngPath) && touched.Add(fr.PngPath))
                        RoaCharacterParser.ApplyRoaHsvRemap(fr.PngPath, neonGreenRemap);
                }
            }

            return spec;
        }

        private static void AttachDefaultHitboxAndImpulse(string frayAnim, PortedCharAnim anim, double scale)
        {
            var totalTicks = Math.Max(1, anim.Frames.Sum(f => f.Ticks));
            var start = Math.Min(totalTicks - 1, Math.Max(1, totalTicks / 3));
            var end = Math.Min(totalTicks - 1, start + Math.Max(1, totalTicks / 3));

            switch (frayAnim)
            {
                case "jab1":
                    anim.Hitboxes.Add(new PortedCharBox(start, end, 10 * scale, -34 * scale, 26 * scale, 26 * scale, 4, 45, 35, 25, 2));
                    break;
                case "tilt_forward":
                case "dash_attack":
                    anim.Hitboxes.Add(new PortedCharBox(start, end, 12 * scale, -36 * scale, 34 * scale, 28 * scale, 8, 40, 55, 55, 3));
                    break;
                case "tilt_up":
                    anim.Hitboxes.Add(new PortedCharBox(start, end, -14 * scale, -58 * scale, 36 * scale, 36 * scale, 7, 85, 55, 55, 3));
                    break;
                case "tilt_down":
                    anim.Hitboxes.Add(new PortedCharBox(start, end, 10 * scale, -20 * scale, 32 * scale, 20 * scale, 6, 65, 48, 45, 3));
                    break;
                case "strong_forward_attack":
                    anim.Hitboxes.Add(new PortedCharBox(start, end, 12 * scale, -40 * scale, 40 * scale, 34 * scale, 14, 40, 75, 85, 5));
                    break;
                case "strong_up_attack":
                    anim.Hitboxes.Add(new PortedCharBox(start, end, -16 * scale, -64 * scale, 42 * scale, 42 * scale, 13, 88, 75, 85, 5));
                    break;
                case "strong_down_attack":
                    anim.Hitboxes.Add(new PortedCharBox(start, end, -24 * scale, -24 * scale, 56 * scale, 24 * scale, 12, 35, 70, 80, 5));
                    break;
                case "aerial_neutral":
                    anim.Hitboxes.Add(new PortedCharBox(start, end, -20 * scale, -42 * scale, 44 * scale, 40 * scale, 7, 45, 50, 50, 3));
                    break;
                case "aerial_forward":
                    anim.Hitboxes.Add(new PortedCharBox(start, end, 10 * scale, -40 * scale, 34 * scale, 32 * scale, 9, 40, 55, 65, 4));
                    break;
                case "aerial_back":
                    anim.Hitboxes.Add(new PortedCharBox(start, end, -42 * scale, -40 * scale, 34 * scale, 32 * scale, 10, 140, 60, 70, 4));
                    break;
                case "aerial_up":
                    anim.Hitboxes.Add(new PortedCharBox(start, end, -16 * scale, -60 * scale, 36 * scale, 34 * scale, 8, 85, 55, 65, 3));
                    break;
                case "aerial_down":
                    anim.Hitboxes.Add(new PortedCharBox(start, end, -14 * scale, -14 * scale, 32 * scale, 30 * scale, 9, 275, 55, 65, 4));
                    break;
                case "special_up":
                    anim.Impulse = new PortedCharImpulse(1, 2.5, -16.5);
                    anim.Hitboxes.Add(new PortedCharBox(start, end, -14 * scale, -50 * scale, 34 * scale, 44 * scale, 8, 80, 60, 55, 4));
                    break;
                case "special_side":
                    anim.Impulse = new PortedCharImpulse(1, 10.5, -1.5);
                    anim.Hitboxes.Add(new PortedCharBox(start, end, 8 * scale, -36 * scale, 34 * scale, 30 * scale, 8, 45, 55, 50, 3));
                    break;
                case "special_down":
                    anim.Hitboxes.Add(new PortedCharBox(start, end, -20 * scale, -30 * scale, 42 * scale, 30 * scale, 9, 70, 55, 50, 4));
                    break;
                case "special_neutral":
                    anim.Hitboxes.Add(new PortedCharBox(start, end, 10 * scale, -38 * scale, 32 * scale, 30 * scale, 7, 45, 48, 45, 3));
                    break;
            }
        }
    }
}
