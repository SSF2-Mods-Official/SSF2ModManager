using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SSF2ModManager.Services.StagePorting;

namespace SSF2ModManager.Services.CharacterPorting
{
    /// <summary>
    /// Compiles a universal <c>ported-char-template-v1.swf</c> once via Flex SDK (<c>mxmlc</c>),
    /// then stamps any <see cref="PortedCharacterSpec"/> into <c>expansions/character/&lt;folder&gt;/</c>
    /// in milliseconds with its FrayReader ZIP pack, physics/attack metadata, costumes, and UI assets.
    /// </summary>
    public static class ExternalCharacterCompiler
    {
        private const string TemplatePlaceholderId = "__ROACHAR_ID_PLACEHOLDER_000000000000000000000000000000000000000__";
        private static readonly byte[] ZipMagic = { 0x50, 0x4B, 0x03, 0x04 }; // PK\x03\x04
        private static readonly SemaphoreSlim TemplateBuildGate = new(1, 1);

        public static async Task<string> CompileIntoExpansionAsync(
            string shellRoot,
            PortedCharacterSpec spec,
            string folderName,
            string linkageId,
            IProgress<string>? progress = null,
            CancellationToken cancellationToken = default)
        {
            var destDir = Path.Combine(ShellWorkspaceService.CharacterExpansionsDirectory(shellRoot), folderName);
            Directory.CreateDirectory(destDir);

            progress?.Report($"Compiling {spec.DisplayName} character SWF…");
            var tplFws = await EnsureUniversalTemplateAsync(shellRoot, progress, cancellationToken).ConfigureAwait(false);
            var packZip = BuildFrayZipBytes(spec, linkageId);
            var renames = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [TemplatePlaceholderId] = linkageId,
                [TemplatePlaceholderId + "_Ext"] = linkageId + "_Ext",
                [TemplatePlaceholderId + "_Proj"] = linkageId + "_Proj"
            };
            var stampedCws = NativeSsf2CharacterSwfBuilder.Build(tplFws, spec, linkageId, packZip, ZipMagic, renames);
            var swfDest = Path.Combine(destDir, folderName + ".swf");
            await File.WriteAllBytesAsync(swfDest, stampedCws, cancellationToken).ConfigureAwait(false);

            // Write assets/*.png for RealExpansionsMod (and bake 74x62 CSS chip select.png)
            var assetsDir = Path.Combine(destDir, "assets");
            Directory.CreateDirectory(assetsDir);
            WriteUiAssets(spec, assetsDir);

            // Write costumes.json
            WriteCostumesJson(spec, Path.Combine(destDir, "costumes.json"));

            // Write info.json
            var info = new JObject
            {
                ["id"] = linkageId,
                ["name"] = spec.DisplayName,
                ["type"] = "Character",
                ["enabled"] = true,
                ["seriesIcon"] = "smash_symbol",
                ["selectFromHead"] = "id=" + linkageId + " pa=192x192",
                ["engine"] = "beta",
                ["v09b"] = false,
                ["highColor"] = false,
                ["portedFrom"] = spec.IsVanilla ? "RivalsOfAetherVanilla" : "RivalsOfAether"
            };
            if (!string.IsNullOrWhiteSpace(spec.Author))
                info["creator"] = spec.Author;
            if (!string.IsNullOrWhiteSpace(spec.Description))
                info["description"] = spec.Description;
            if (!string.IsNullOrWhiteSpace(spec.RoaWorkshopId))
                info["roaWorkshopId"] = spec.RoaWorkshopId;

            await File.WriteAllTextAsync(
                Path.Combine(destDir, "info.json"),
                info.ToString(Formatting.Indented),
                cancellationToken).ConfigureAwait(false);

            DebugLogger.Log($"[char_port] stamped id={linkageId} folder={folderName} swf={swfDest} anims={spec.Animations.Count}");
            return destDir;
        }

        public static byte[] BuildFrayZipBytes(PortedCharacterSpec spec, string linkageId)
        {
            var animsArr = new JArray();
            var layersArr = new JArray();
            var keyframesArr = new JArray();
            var symbolsArr = new JArray();
            var imageEntries = new Dictionary<string, (string Guid, string PngPath)>(StringComparer.OrdinalIgnoreCase);

            string EnsureImageGuid(string pngPath, string animName, int frameIdx)
            {
                if (imageEntries.TryGetValue(pngPath, out var existing))
                    return existing.Guid;
                var guid = Guid.NewGuid().ToString();
                var relPath = $"sprites/{animName}_{frameIdx:D3}.png";
                imageEntries[pngPath] = (guid, relPath);
                return guid;
            }

            foreach (var (animName, anim) in spec.Animations.OrderBy(kv => kv.Key, StringComparer.Ordinal))
            {
                if (anim.Frames.Count == 0)
                    continue;
                var layerIds = new JArray();

                // 1. Image layer
                var imgLayerId = Guid.NewGuid().ToString();
                var imgKfIds = new JArray();
                for (var fi = 0; fi < anim.Frames.Count; fi++)
                {
                    var fr = anim.Frames[fi];
                    var imgGuid = EnsureImageGuid(fr.PngPath, animName, fi);
                    var symId = Guid.NewGuid().ToString();
                    symbolsArr.Add(new JObject
                    {
                        ["$id"] = symId,
                        ["type"] = "IMAGE",
                        ["imageAsset"] = imgGuid,
                        ["x"] = -fr.OriginX * spec.Scale,
                        ["y"] = -fr.OriginY * spec.Scale,
                        ["pivotX"] = fr.OriginX * spec.Scale,
                        ["pivotY"] = fr.OriginY * spec.Scale,
                        ["scaleX"] = spec.Scale,
                        ["scaleY"] = spec.Scale,
                        ["rotation"] = 0,
                        ["alpha"] = 1
                    });
                    var kfId = Guid.NewGuid().ToString();
                    keyframesArr.Add(new JObject
                    {
                        ["$id"] = kfId,
                        ["type"] = "IMAGE",
                        ["length"] = Math.Max(1, fr.Ticks),
                        ["tweened"] = false,
                        ["tweenType"] = "LINEAR",
                        ["symbol"] = symId
                    });
                    imgKfIds.Add(kfId);
                }
                layersArr.Add(new JObject
                {
                    ["$id"] = imgLayerId,
                    ["type"] = "IMAGE",
                    ["hidden"] = false,
                    ["locked"] = false,
                    ["name"] = "Image Layer",
                    ["keyframes"] = imgKfIds
                });
                layerIds.Add(imgLayerId);

                var totalTicks = Math.Max(1, anim.Frames.Sum(f => Math.Max(1, f.Ticks)));

                // 2. Hurtbox layer (standing/crouching)
                var hbLayerId = Guid.NewGuid().ToString();
                var hbSymId = Guid.NewGuid().ToString();
                var hbW = Math.Max(24.0, spec.Stats.Width);
                var hbH = animName == "crouch_loop" ? Math.Max(22.0, spec.Stats.Height * 0.55) : Math.Max(36.0, spec.Stats.Height);
                symbolsArr.Add(new JObject
                {
                    ["$id"] = hbSymId,
                    ["type"] = "COLLISION_BOX",
                    ["x"] = -hbW * 0.5,
                    ["y"] = -hbH,
                    ["scaleX"] = hbW,
                    ["scaleY"] = hbH,
                    ["pivotX"] = hbW * 0.5,
                    ["pivotY"] = hbH * 0.5,
                    ["rotation"] = 0
                });
                var hbKfId = Guid.NewGuid().ToString();
                keyframesArr.Add(new JObject
                {
                    ["$id"] = hbKfId,
                    ["type"] = "COLLISION_BOX",
                    ["length"] = totalTicks,
                    ["tweened"] = false,
                    ["symbol"] = hbSymId
                });
                layersArr.Add(new JObject
                {
                    ["$id"] = hbLayerId,
                    ["type"] = "COLLISION_BOX",
                    ["hidden"] = false,
                    ["locked"] = false,
                    ["name"] = "hurtbox0",
                    ["pluginMetadata"] = new JObject
                    {
                        ["com.fraymakers.FraymakersMetadata"] = new JObject
                        {
                            ["collisionBoxType"] = "HURT_BOX",
                            ["index"] = 0
                        }
                    },
                    ["keyframes"] = new JArray { hbKfId }
                });
                layerIds.Add(hbLayerId);

                // 3. Hitbox / Grabbox layers
                void AddBoxLayers(IReadOnlyList<PortedCharBox> boxes, string boxType)
                {
                    for (var bi = 0; bi < boxes.Count; bi++)
                    {
                        var b = boxes[bi];
                        var blId = Guid.NewGuid().ToString();
                        var kfs = new JArray();
                        if (b.StartTick > 0)
                        {
                            var preKf = Guid.NewGuid().ToString();
                            keyframesArr.Add(new JObject
                            {
                                ["$id"] = preKf,
                                ["type"] = "COLLISION_BOX",
                                ["length"] = b.StartTick
                            });
                            kfs.Add(preKf);
                        }
                        var symId = Guid.NewGuid().ToString();
                        symbolsArr.Add(new JObject
                        {
                            ["$id"] = symId,
                            ["type"] = "COLLISION_BOX",
                            ["x"] = b.X,
                            ["y"] = b.Y,
                            ["scaleX"] = b.W,
                            ["scaleY"] = b.H,
                            ["pivotX"] = b.W * 0.5,
                            ["pivotY"] = b.H * 0.5,
                            ["rotation"] = 0
                        });
                        var actKf = Guid.NewGuid().ToString();
                        keyframesArr.Add(new JObject
                        {
                            ["$id"] = actKf,
                            ["type"] = "COLLISION_BOX",
                            ["length"] = Math.Max(1, b.EndTick - b.StartTick + 1),
                            ["symbol"] = symId
                        });
                        kfs.Add(actKf);
                        var remain = totalTicks - (b.EndTick + 1);
                        if (remain > 0)
                        {
                            var postKf = Guid.NewGuid().ToString();
                            keyframesArr.Add(new JObject
                            {
                                ["$id"] = postKf,
                                ["type"] = "COLLISION_BOX",
                                ["length"] = remain
                            });
                            kfs.Add(postKf);
                        }
                        layersArr.Add(new JObject
                        {
                            ["$id"] = blId,
                            ["type"] = "COLLISION_BOX",
                            ["hidden"] = false,
                            ["locked"] = false,
                            ["name"] = $"{boxType.ToLowerInvariant()}{bi}",
                            ["pluginMetadata"] = new JObject
                            {
                                ["com.fraymakers.FraymakersMetadata"] = new JObject
                                {
                                    ["collisionBoxType"] = boxType,
                                    ["index"] = bi
                                }
                            },
                            ["keyframes"] = kfs
                        });
                        layerIds.Add(blId);
                    }
                }

                AddBoxLayers(anim.Hitboxes, "HIT_BOX");
                AddBoxLayers(anim.Grabboxes, "GRAB_BOX");

                animsArr.Add(new JObject
                {
                    ["$id"] = Guid.NewGuid().ToString(),
                    ["name"] = animName,
                    ["layers"] = layerIds
                });
            }

            // Projectile animations
            foreach (var proj in spec.Projectiles)
            {
                if (proj.Frames.Count == 0) continue;
                var imgLayerId = Guid.NewGuid().ToString();
                var kfs = new JArray();
                for (var fi = 0; fi < proj.Frames.Count; fi++)
                {
                    var fr = proj.Frames[fi];
                    var imgGuid = EnsureImageGuid(fr.PngPath, proj.AnimName, fi);
                    var symId = Guid.NewGuid().ToString();
                    symbolsArr.Add(new JObject
                    {
                        ["$id"] = symId,
                        ["type"] = "IMAGE",
                        ["imageAsset"] = imgGuid,
                        ["x"] = -fr.OriginX * spec.Scale,
                        ["y"] = -fr.OriginY * spec.Scale,
                        ["pivotX"] = fr.OriginX * spec.Scale,
                        ["pivotY"] = fr.OriginY * spec.Scale,
                        ["scaleX"] = spec.Scale,
                        ["scaleY"] = spec.Scale,
                        ["rotation"] = 0,
                        ["alpha"] = 1
                    });
                    var kfId = Guid.NewGuid().ToString();
                    keyframesArr.Add(new JObject
                    {
                        ["$id"] = kfId,
                        ["type"] = "IMAGE",
                        ["length"] = Math.Max(1, fr.Ticks),
                        ["symbol"] = symId
                    });
                    kfs.Add(kfId);
                }
                layersArr.Add(new JObject
                {
                    ["$id"] = imgLayerId,
                    ["type"] = "IMAGE",
                    ["hidden"] = false,
                    ["locked"] = false,
                    ["name"] = "Image Layer",
                    ["keyframes"] = kfs
                });
                animsArr.Add(new JObject
                {
                    ["$id"] = Guid.NewGuid().ToString(),
                    ["name"] = proj.AnimName,
                    ["layers"] = new JArray { imgLayerId }
                });
            }

            var entityJson = new JObject
            {
                ["id"] = linkageId,
                ["guid"] = Guid.NewGuid().ToString(),
                ["version"] = "0.1.0",
                ["animations"] = animsArr,
                ["layers"] = layersArr,
                ["keyframes"] = keyframesArr,
                ["symbols"] = symbolsArr
            };

            // Build roa_character.json (stats, aData, pData)
            var aData = new JObject();
            void MapAttack(string ssf2State, string frayAnim, bool smash = false)
            {
                if (!spec.Animations.TryGetValue(frayAnim, out var an) || an.Hitboxes.Count == 0)
                    return;
                var ab = new JObject();
                for (var i = 0; i < Math.Min(3, an.Hitboxes.Count); i++)
                {
                    var b = an.Hitboxes[i];
                    var key = i == 0 ? "attackBox" : "attackBox" + (i + 1);
                    ab[key] = new JObject
                    {
                        ["damage"] = b.Damage,
                        ["direction"] = b.Angle,
                        ["kbConstant"] = b.BaseKb,
                        ["power"] = b.KbScale,
                        ["hitStun"] = b.Hitpause,
                        ["effect_id"] = "effect_hit2",
                        ["effectSound"] = b.EffectSound
                    };
                }
                var obj = new JObject { ["attackBoxes"] = ab };
                if (smash)
                {
                    obj["chargetime_max"] = 40;
                    obj["canFallOff"] = false;
                    obj["chargeClick"] = true;
                }
                aData[ssf2State] = obj;
            }

            MapAttack("a", "jab1");
            MapAttack("a_forward", "dash_attack");
            MapAttack("a_forward_tilt", "tilt_forward");
            MapAttack("a_up_tilt", "tilt_up");
            MapAttack("a_down", "tilt_down");
            MapAttack("crouch_attack", "tilt_down");
            MapAttack("a_forwardsmash", "strong_forward_attack", smash: true);
            MapAttack("a_up", "strong_up_attack", smash: true);
            MapAttack("a_downsmash", "strong_down_attack", smash: true);
            MapAttack("a_air", "aerial_neutral");
            MapAttack("a_air_forward", "aerial_forward");
            MapAttack("a_air_backward", "aerial_back");
            MapAttack("a_air_up", "aerial_up");
            MapAttack("a_air_down", "aerial_down");
            MapAttack("b", "special_neutral");
            MapAttack("b_air", "special_neutral_air");
            MapAttack("b_forward", "special_side");
            MapAttack("b_forward_air", "special_side_air");
            MapAttack("b_up", "special_up");
            MapAttack("b_up_air", "special_up_air");
            MapAttack("b_down", "special_down");
            MapAttack("b_down_air", "special_down_air");
            MapAttack("ledge_attack", "ledge_attack");
            MapAttack("getup_attack", "crash_attack");

            var pData = new JObject();
            foreach (var p in spec.Projectiles)
            {
                pData[p.Slot] = new JObject
                {
                    ["statsName"] = p.Slot,
                    ["linkage_id"] = p.LinkageId,
                    ["width"] = p.Width,
                    ["height"] = p.Height,
                    ["gravity"] = p.Gravity,
                    ["max_ySpeed"] = 18,
                    ["shadow"] = true,
                    ["xspeed"] = p.XSpeed,
                    ["yspeed"] = p.YSpeed,
                    ["time_max"] = p.Lifetime,
                    ["xoffset"] = p.XOffset,
                    ["yoffset"] = p.YOffset,
                    ["limit"] = 2,
                    ["attack_idle"] = new JObject
                    {
                        ["attackBoxes"] = new JObject
                        {
                            ["attackBox"] = new JObject
                            {
                                ["damage"] = p.Damage,
                                ["direction"] = p.Angle,
                                ["kbConstant"] = p.BaseKb,
                                ["power"] = p.KbScale,
                                ["effect_id"] = "effect_hit2",
                                ["effectSound"] = "brawl_kick_m"
                            }
                        }
                    }
                };
            }

            var s = spec.Stats;
            var charRecordJson = new JObject
            {
                ["cData"] = new JObject
                {
                    ["statsName"] = linkageId,
                    ["displayName"] = spec.DisplayName,
                    ["linkage_id"] = linkageId,
                    ["width"] = s.Width,
                    ["height"] = s.Height,
                    ["weight1"] = s.Weight,
                    ["gravity"] = s.Gravity,
                    ["jumpSpeed"] = s.JumpSpeed,
                    ["jumpSpeedMidair"] = s.JumpSpeedMidair,
                    ["jumpSpeedList"] = s.JumpSpeedMidair.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    ["shortHopSpeed"] = s.ShortHopSpeed,
                    ["max_jumpSpeed"] = s.ShortHopSpeed,
                    ["max_jump"] = s.MaxJump,
                    ["fastFallSpeed"] = s.FastFallSpeed,
                    ["max_ySpeed"] = s.MaxYSpeed,
                    ["norm_xSpeed"] = s.NormXSpeed,
                    ["max_xSpeed"] = s.MaxXSpeed,
                    ["accel_start"] = s.AccelStart,
                    ["accel_start_dash"] = s.AccelStartDash,
                    ["accel_rate"] = s.AccelRate,
                    ["accel_rate_air"] = s.AccelRateAir,
                    ["decel_rate"] = s.DecelRate,
                    ["decel_rate_air"] = s.DecelRateAir,
                    ["dodgeSpeed"] = s.DodgeSpeed,
                    ["roll_speed"] = s.RollSpeed,
                    ["wallJump"] = s.WallJump,
                    ["cam_width"] = 200,
                    ["cam_height"] = 250,
                    ["cam_x_offset"] = 25,
                    ["cam_y_offset"] = 75,
                    ["max_projectile"] = 2,
                    ["power"] = linkageId,
                    ["normalStats_id"] = linkageId
                },
                ["aData"] = aData,
                ["pData"] = pData
            };

            var roaActions = new JObject();
            void AddRoaAction(string ssf2Label, string frayAnim, bool isUpSpecial = false)
            {
                if (!spec.Animations.TryGetValue(frayAnim, out var an)) return;
                var obj = new JObject();
                if (!string.IsNullOrWhiteSpace(an.FireProjectileSlot))
                {
                    obj["projSlot"] = an.FireProjectileSlot;
                    obj["projTick"] = Math.Max(0, an.FireProjectileTick);
                }
                if (an.Impulse != null)
                {
                    obj["impTick"] = Math.Max(0, an.Impulse.Tick);
                    if (an.Impulse.Vx.HasValue) obj["impVx"] = an.Impulse.Vx.Value;
                    if (an.Impulse.Vy.HasValue) obj["impVy"] = an.Impulse.Vy.Value;
                }
                if (!string.IsNullOrWhiteSpace(an.SfxName) && spec.SfxWavPaths.ContainsKey(an.SfxName))
                    obj["sfx"] = an.SfxName;
                if (isUpSpecial) obj["isUpSpecial"] = true;
                if (obj.Count > 0) roaActions[ssf2Label] = obj;
            }
            AddRoaAction("a", "jab1");
            AddRoaAction("a_forward", "dash_attack");
            AddRoaAction("a_forward_tilt", "tilt_forward");
            AddRoaAction("a_up_tilt", "tilt_up");
            AddRoaAction("a_down", "tilt_down");
            AddRoaAction("crouch_attack", "tilt_down");
            AddRoaAction("a_forwardsmash", "strong_forward_attack");
            AddRoaAction("a_up", "strong_up_attack");
            AddRoaAction("a_downsmash", "strong_down_attack");
            AddRoaAction("a_air", "aerial_neutral");
            AddRoaAction("a_air_forward", "aerial_forward");
            AddRoaAction("a_air_backward", "aerial_back");
            AddRoaAction("a_air_up", "aerial_up");
            AddRoaAction("a_air_down", "aerial_down");
            AddRoaAction("b", "special_neutral");
            AddRoaAction("b_air", "special_neutral_air");
            AddRoaAction("b_forward", "special_side");
            AddRoaAction("b_forward_air", "special_side_air");
            AddRoaAction("b_up", "special_up", isUpSpecial: true);
            AddRoaAction("b_up_air", "special_up_air", isUpSpecial: true);
            AddRoaAction("b_down", "special_down");
            AddRoaAction("b_down_air", "special_down_air");
            AddRoaAction("ledge_attack", "ledge_attack");
            AddRoaAction("getup_attack", "crash_attack");
            AddRoaAction("taunt", "emote");
            charRecordJson["roaActions"] = roaActions;

            // Build roa_meta.json for FrayBody (custom SFX, impulses, multi-projectiles)
            var soundsObj = new JObject();
            var impulsesObj = new JObject();
            var projTrigArr = new JArray();

            string? Ssf2StateForAnim(string animName) => animName switch
            {
                "special_up" => "b_up",
                "special_up_air" => "b_up_air",
                "special_side" => "b_forward",
                "special_side_air" => "b_forward_air",
                "special_down" => "b_down",
                "special_down_air" => "b_down_air",
                "special_neutral" => "b",
                "special_neutral_air" => "b_air",
                "dash_attack" => "a_forward",
                _ => null
            };

            foreach (var (animName, anim) in spec.Animations)
            {
                if (!string.IsNullOrWhiteSpace(anim.SfxName) && spec.SfxWavPaths.ContainsKey(anim.SfxName))
                    soundsObj[animName] = anim.SfxName;

                var state = Ssf2StateForAnim(animName);
                if (state != null && anim.Impulse != null)
                {
                    var imp = new JObject { ["tick"] = anim.Impulse.Tick };
                    if (anim.Impulse.Vx.HasValue) imp["vx"] = anim.Impulse.Vx.Value;
                    if (anim.Impulse.Vy.HasValue) imp["vy"] = anim.Impulse.Vy.Value;
                    impulsesObj[state] = imp;
                }
                if (state != null && !string.IsNullOrWhiteSpace(anim.FireProjectileSlot))
                {
                    projTrigArr.Add(new JObject
                    {
                        ["label"] = state,
                        ["slot"] = anim.FireProjectileSlot,
                        ["fireTick"] = anim.FireProjectileTick
                    });
                }
            }

            if (spec.SfxWavPaths.Count > 0)
            {
                string? FindWavByHint(params string[] hints)
                {
                    foreach (var hint in hints)
                    {
                        var hit = spec.SfxWavPaths.Keys.FirstOrDefault(k => k.Contains(hint, StringComparison.OrdinalIgnoreCase));
                        if (!string.IsNullOrEmpty(hit)) return hit;
                    }
                    return spec.SfxWavPaths.Keys.FirstOrDefault();
                }

                void EnsureSound(string key, params string[] hints)
                {
                    if (soundsObj[key] != null) return;
                    var w = FindWavByHint(hints);
                    if (!string.IsNullOrEmpty(w)) soundsObj[key] = w;
                }

                EnsureSound("jump", "jump", "whoosh");
                EnsureSound("jump_midair", "doublejump", "jump", "whoosh");
                EnsureSound("land", "land", "step");
                EnsureSound("hurt", "hurt", "hit");
                EnsureSound("a", "jab", "attack", "swipe", "whoosh");
                EnsureSound("b", "special", "charge", "fire", "attack");
                EnsureSound("grab", "grab", "attack");
            }

            var roaMetaJson = new JObject
            {
                ["sounds"] = soundsObj,
                ["impulses"] = impulsesObj,
                ["projectiles"] = projTrigArr
            };

            // Write seekable ZIP so every local header has exact compressed size for FrayZip.read()
            using var ms = new MemoryStream();
            using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
            {
                void WriteEntry(string entryName, byte[] data)
                {
                    var e = zip.CreateEntry(entryName, CompressionLevel.Optimal);
                    using var es = e.Open();
                    es.Write(data, 0, data.Length);
                }

                WriteEntry("entities/character.entity", Encoding.UTF8.GetBytes(entityJson.ToString(Formatting.None)));
                WriteEntry("entities/roa_character.json", Encoding.UTF8.GetBytes(charRecordJson.ToString(Formatting.None)));
                WriteEntry("entities/roa_meta.json", Encoding.UTF8.GetBytes(roaMetaJson.ToString(Formatting.None)));

                var addedPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var (srcPng, (guid, relPath)) in imageEntries)
                {
                    if (!addedPaths.Add(relPath) || !File.Exists(srcPng)) continue;
                    WriteEntry(relPath, File.ReadAllBytes(srcPng));
                    WriteEntry(relPath + ".meta", Encoding.UTF8.GetBytes(new JObject { ["guid"] = guid }.ToString(Formatting.None)));
                }

                foreach (var (sfxName, wavPath) in spec.SfxWavPaths)
                {
                    if (File.Exists(wavPath))
                        WriteEntry($"audio/{sfxName}.wav", File.ReadAllBytes(wavPath));
                }
            }
            return ms.ToArray();
        }

        private static void WriteUiAssets(PortedCharacterSpec spec, string assetsDir)
        {
            void CopyOrFallback(string? src, string dstName, int w, int h)
            {
                var dst = Path.Combine(assetsDir, dstName);
                if (!string.IsNullOrWhiteSpace(src) && File.Exists(src))
                {
                    File.Copy(src, dst, overwrite: true);
                    return;
                }
                using var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
                using (var g = Graphics.FromImage(bmp)) g.Clear(Color.Transparent);
                bmp.Save(dst, ImageFormat.Png);
            }

            CopyOrFallback(spec.CharSelectPngPath, "charselect.png", 192, 192);
            CopyOrFallback(spec.CharSelectPngPath, "classic.png", 192, 192);
            CopyOrFallback(spec.CharSelectPngPath, "allstar.png", 192, 192);
            CopyOrFallback(spec.CharSelectPngPath, "trophy.png", 192, 192);
            CopyOrFallback(spec.SelectPngPath, "select_src.png", 54, 48);
            try
            {
                CssSelectChipPng.WriteSelectChip(assetsDir, spec.DisplayName);
            }
            catch
            {
                CopyOrFallback(spec.SelectPngPath, "select.png", 54, 48);
            }
            CopyOrFallback(spec.StockPngPath, "stock.png", 28, 28);
            CopyOrFallback(spec.SeriesIconPngPath ?? spec.StockPngPath, "series_icon.png", 28, 28);
        }

        private static void WriteCostumesJson(PortedCharacterSpec spec, string outPath)
        {
            var arr = new JArray();
            var list = spec.Costumes.Count > 0 ? spec.Costumes : new List<PortedCharCostume> { new() };
            for (var i = 0; i < list.Count; i++)
            {
                var c = list[i];
                var obj = new JObject
                {
                    ["hue"] = c.Hue,
                    ["saturation"] = c.Saturation,
                    ["brightness"] = c.Brightness,
                    ["contrast"] = c.Contrast,
                    ["paletteSwap"] = new JObject
                    {
                        ["colors"] = new JArray(c.SrcColors),
                        ["replacements"] = new JArray(c.DstColors)
                    },
                    ["paletteSwapPA"] = new JObject
                    {
                        ["colors"] = new JArray(c.SrcColors),
                        ["replacements"] = new JArray(c.DstColors)
                    }
                };
                if (i == 0) obj["base"] = true;
                arr.Add(obj);
            }
            File.WriteAllText(outPath, arr.ToString(Formatting.None), Encoding.UTF8);
        }

        private static async Task<byte[]> EnsureUniversalTemplateAsync(
            string shellRoot,
            IProgress<string>? progress,
            CancellationToken cancellationToken)
        {
            var cachePath = Path.Combine(ManagerTemp.Root, "ported-char-native-v3.swf");
            if (File.Exists(cachePath))
                return await File.ReadAllBytesAsync(cachePath, cancellationToken).ConfigureAwait(false);

            await TemplateBuildGate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                if (File.Exists(cachePath))
                    return await File.ReadAllBytesAsync(cachePath, cancellationToken).ConfigureAwait(false);

                var n2fRoot = AppPaths.Next2FlashRoot;
                if (string.IsNullOrWhiteSpace(n2fRoot) || !Directory.Exists(n2fRoot))
                    throw new InvalidOperationException("Next2Flash was not found. Run setup in Settings to install Next2Flash.");

                var airConfig = ExternalStageCompiler.AirConfig(n2fRoot)
                    ?? throw new FileNotFoundException("air-config.xml was not found under Next2Flash.");

                var sdkSourceRoot = await EnsureDonorCharacterLibraryAsync(shellRoot, n2fRoot, cancellationToken).ConfigureAwait(false);

                var work = ManagerTemp.NewJob("roa-char-tpl");
                try
                {
                    var srcDir = Path.Combine(work, "src");
                    var packDir = Path.Combine(srcDir, "_pack");
                    Directory.CreateDirectory(packDir);

                    // Placeholder ZIP starting with PK\x03\x04 so StampTemplateSwfWithRenames finds it cleanly
                    using (var zms = new MemoryStream())
                    {
                        using (var z = new ZipArchive(zms, ZipArchiveMode.Create, leaveOpen: true))
                        {
                            var e = z.CreateEntry("placeholder.txt");
                            using var s = e.Open();
                            s.Write(Encoding.ASCII.GetBytes("ROACHAR"));
                        }
                        await File.WriteAllBytesAsync(Path.Combine(packDir, "char.bin"), zms.ToArray(), cancellationToken).ConfigureAwait(false);
                    }

                    await File.WriteAllTextAsync(Path.Combine(srcDir, "Main.as"), BuildMainAs(), Encoding.UTF8, cancellationToken).ConfigureAwait(false);
                    await File.WriteAllTextAsync(Path.Combine(srcDir, $"{TemplatePlaceholderId}.as"), BuildFighterMcAs(), Encoding.UTF8, cancellationToken).ConfigureAwait(false);
                    await File.WriteAllTextAsync(Path.Combine(srcDir, $"{TemplatePlaceholderId}_Ext.as"), BuildCharExtAs(), Encoding.UTF8, cancellationToken).ConfigureAwait(false);
                    await File.WriteAllTextAsync(Path.Combine(srcDir, $"{TemplatePlaceholderId}_Proj.as"), BuildProjExtAs(), Encoding.UTF8, cancellationToken).ConfigureAwait(false);
                    foreach (var pCls in new[] { "NeutralSpecialProjectile", "SideSpecialProjectile", "UpSpecialProjectile", "DownSpecialProjectile" })
                    {
                        await File.WriteAllTextAsync(Path.Combine(srcDir, $"{pCls}.as"), BuildProjMcAs(pCls), Encoding.UTF8, cancellationToken).ConfigureAwait(false);
                    }

                    var outSwf = Path.Combine(work, "tpl.swf");
                    var args = new List<string>
                    {
                        "mxmlc",
                        "--",
                        "+flexlib=" + Path.GetDirectoryName(airConfig),
                        "-strict=false",
                        "-warnings=false",
                        "-swf-version=40",
                        "-load-config+=" + airConfig,
                        "-source-path+=" + sdkSourceRoot,
                        "-source-path+=" + srcDir,
                        $"-includes={TemplatePlaceholderId}",
                        $"-includes={TemplatePlaceholderId}_Ext",
                        $"-includes={TemplatePlaceholderId}_Proj",
                        "-includes=NeutralSpecialProjectile",
                        "-includes=SideSpecialProjectile",
                        "-includes=UpSpecialProjectile",
                        "-includes=DownSpecialProjectile",
                        "-output", outSwf,
                        Path.Combine(srcDir, "Main.as")
                    };

                    var (code, log) = await ExternalStageCompiler.RunN2fAsync(n2fRoot, args.ToArray(), cancellationToken).ConfigureAwait(false);
                    if (code != 0 || !File.Exists(outSwf))
                        throw new InvalidOperationException($"Next2Flash template character compile failed (exit {code}):\n{log}");

                    var fws = SwfPackage.ToSwf(await File.ReadAllBytesAsync(outSwf, cancellationToken).ConfigureAwait(false));
                    Directory.CreateDirectory(Path.GetDirectoryName(cachePath)!);
                    await File.WriteAllBytesAsync(cachePath, fws, cancellationToken).ConfigureAwait(false);
                    return fws;
                }
                finally
                {
                    try { Directory.Delete(work, true); } catch { }
                }
            }
            finally
            {
                TemplateBuildGate.Release();
            }
        }

        private static async Task<string> EnsureDonorCharacterLibraryAsync(
            string shellRoot,
            string n2fRoot,
            CancellationToken cancellationToken)
        {
            var cacheRoot = Path.Combine(ManagerTemp.Root, "char-sdk-cache-v1");
            var marker = Path.Combine(cacheRoot, ".sdk-ready");
            if (File.Exists(marker) && Directory.EnumerateFiles(cacheRoot, "SSF2Character.as", SearchOption.AllDirectories).Any())
            {
                var sample = Directory.EnumerateFiles(cacheRoot, "SSF2Character.as", SearchOption.AllDirectories).First();
                return Path.GetDirectoryName(sample)!;
            }

            string? donor = null;
            var dataChar = Path.Combine(shellRoot, "data", "character");
            if (Directory.Exists(dataChar))
            {
                donor = Directory.EnumerateFiles(dataChar, "*.*")
                    .Where(f => f.EndsWith(".swf", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".ssf", StringComparison.OrdinalIgnoreCase))
                    .OrderBy(f => new FileInfo(f).Length)
                    .FirstOrDefault();
            }
            if (donor == null)
            {
                var expChar = Path.Combine(shellRoot, "expansions", "character");
                if (Directory.Exists(expChar))
                {
                    donor = Directory.EnumerateFiles(expChar, "*.swf", SearchOption.AllDirectories)
                        .Where(f => !Path.GetFileName(f).Equals("assets.swf", StringComparison.OrdinalIgnoreCase))
                        .OrderBy(f => new FileInfo(f).Length)
                        .FirstOrDefault();
                }
            }
            if (donor == null)
            {
                var frankie = Path.Combine(AppContext.BaseDirectory, "SSF2 Shell", "expansions", "character", "Frankie", "Frankie.swf");
                if (File.Exists(frankie)) donor = frankie;
            }
            if (donor == null)
                throw new FileNotFoundException("No donor character SWF/SSF found in SSF2 Shell to pull SSF2Character.as.");

            if (Directory.Exists(cacheRoot))
                Directory.Delete(cacheRoot, true);
            Directory.CreateDirectory(cacheRoot);

            var tempDonor = Path.Combine(cacheRoot, "donor.swf");
            var bytes = SwfPackage.ToSwf(await File.ReadAllBytesAsync(donor, cancellationToken).ConfigureAwait(false));
            await File.WriteAllBytesAsync(tempDonor, bytes, cancellationToken).ConfigureAwait(false);

            var (code, log) = await ExternalStageCompiler.RunN2fAsync(n2fRoot, new[] { "decompile", tempDonor, "--all", "-d", cacheRoot }, cancellationToken).ConfigureAwait(false);
            try { File.Delete(tempDonor); } catch { }

            ExternalStageCompiler.PruneDonorClasses(cacheRoot);
            foreach (var file in Directory.EnumerateFiles(cacheRoot, "*.as", SearchOption.AllDirectories).ToList())
            {
                var src = File.ReadAllText(file);
                var name = FrayStageExportService.FirstClassName(src) ?? "";
                if (!name.StartsWith("SSF2", StringComparison.Ordinal)
                    && (src.Contains("extends SSF2Character", StringComparison.Ordinal) || src.Contains("extends SSF2Projectile", StringComparison.Ordinal)))
                {
                    File.Delete(file);
                }
            }

            var charApi = Directory.EnumerateFiles(cacheRoot, "SSF2Character.as", SearchOption.AllDirectories).FirstOrDefault()
                ?? throw new InvalidOperationException($"Pulled donor character library did not contain SSF2Character.as (exit {code}):\n{log}");

            await File.WriteAllTextAsync(marker, DateTime.UtcNow.ToString("O"), cancellationToken).ConfigureAwait(false);
            return Path.GetDirectoryName(charApi)!;
        }

        private static string BuildMainAs() => $@"package
{{
   import flash.utils.ByteArray;
   import flash.utils.CompressionAlgorithm;
   import flash.utils.Endian;

   public dynamic class Main extends SSF2Asset
   {{
      [Embed(source=""_pack/char.bin"", mimeType=""application/octet-stream"")]
      public static const pack:Class;

      private static var s_record:Object = null;

      public function Main()
      {{
         super();
         var rec:Object = characterRecord();
         register(""id"", ""{TemplatePlaceholderId}"");
         register(""guid"", ""{Guid.NewGuid()}"");
         register(""resources"", {{
            movieclips: [""{TemplatePlaceholderId}"", ""NeutralSpecialProjectile"", ""SideSpecialProjectile"", ""UpSpecialProjectile"", ""DownSpecialProjectile""]
         }});
         register(""characters"", [rec]);
      }}

      public static function characterRecord() : Object
      {{
         if (s_record) return s_record;
         var raw:ByteArray = new pack() as ByteArray;
         var parsed:Object = readJsonFromZip(raw, ""entities/roa_character.json"");
         if (!parsed) parsed = {{ cData: {{}}, aData: {{}}, pData: {{}} }};
         parsed.cData.classAPI = {TemplatePlaceholderId}_Ext;
         if (parsed.pData)
         {{
            for (var k:String in parsed.pData)
            {{
               if (parsed.pData[k]) parsed.pData[k].classAPI = {TemplatePlaceholderId}_Proj;
            }}
         }}
         s_record = parsed;
         return s_record;
      }}

      private static function readJsonFromZip(ba:ByteArray, targetName:String) : Object
      {{
         if (!ba) return null;
         ba.endian = Endian.LITTLE_ENDIAN;
         ba.position = 0;
         while (ba.bytesAvailable >= 30)
         {{
            var sig:uint = ba.readUnsignedInt();
            if (sig != 0x04034b50) break;
            ba.readUnsignedShort();
            ba.readUnsignedShort();
            var method:uint = ba.readUnsignedShort();
            ba.readUnsignedShort();
            ba.readUnsignedShort();
            ba.readUnsignedInt();
            var comp:uint = ba.readUnsignedInt();
            ba.readUnsignedInt();
            var nlen:uint = ba.readUnsignedShort();
            var elen:uint = ba.readUnsignedShort();
            var name:String = ba.readUTFBytes(nlen);
            ba.position += elen;
            if (name == targetName)
            {{
               var data:ByteArray = new ByteArray();
               if (comp > 0) ba.readBytes(data, 0, comp);
               if (method == 8) data.uncompress(CompressionAlgorithm.DEFLATE);
               data.position = 0;
               try {{ return JSON.parse(data.readUTFBytes(data.length)); }} catch (e:*) {{ return null; }}
            }}
            ba.position += comp;
         }}
         return null;
      }}
   }}
}}";

        private static string BuildFighterMcAs() => $@"package
{{
   import flash.display.MovieClip;

   public dynamic class {TemplatePlaceholderId} extends MovieClip
   {{
      public function {TemplatePlaceholderId}()
      {{
         super();
      }}
   }}
}}";

        private static string BuildCharExtAs() => $@"package
{{
   import flash.display.MovieClip;

   public class {TemplatePlaceholderId}_Ext extends SSF2Character
   {{
      private var m_projCooldown:int = 0;
      private var m_lastAnim:String = """";
      private var m_animTicks:int = 0;
      private var m_prevFrame:int = 0;

      public function {TemplatePlaceholderId}_Ext(api:*)
      {{
         super(api);
      }}

      override public function getOwnStats() : Object
      {{
         return Main.characterRecord();
      }}

      private static function isOneShotAnim(anim:String) : Boolean
      {{
         if (!anim || anim.length == 0) return false;
         if (anim == ""a"" || anim.indexOf(""a_"") == 0 || anim == ""b"" || anim.indexOf(""b_"") == 0) return true;
         if (anim.indexOf(""item_"") == 0 || anim == ""item"") return true;
         switch (anim)
         {{
            case ""crouch_attack"":
            case ""ledge_attack"":
            case ""getup_attack"":
            case ""toss"":
            case ""toss_air"":
            case ""special"":
            case ""land"":
            case ""heavyland"":
            case ""skid"":
            case ""roll"":
            case ""dodgeroll"":
            case ""sidestep"":
            case ""airdodge"":
            case ""grab"":
            case ""grab_attack"":
            case ""grab_fail"":
            case ""throw_forward"":
            case ""throw_back"":
            case ""throw_up"":
            case ""throw_down"":
            case ""climbup"":
            case ""rollup"":
            case ""ledge_climb"":
            case ""ledge_roll"":
            case ""ledge_jump"":
            case ""tech_ground"":
            case ""tech_roll"":
            case ""crash_getup"":
            case ""crash_roll"":
            case ""crash_attack"":
            case ""jump_start"":
            case ""jump_squat"":
            case ""jump_midair"":
            case ""jump_air"":
            case ""dash_start"":
            case ""dash_stop"":
            case ""run_turn"":
            case ""walk_turn"":
            case ""turn"":
            case ""crouch_start"":
            case ""crouch_end"":
            case ""hurt"":
            case ""hurt_air"":
            case ""hurt_light"":
            case ""hurt_heavy"":
            case ""shield_break"":
            case ""shield_stun"":
            case ""shield_end"":
            case ""taunt"":
            case ""entrance"":
               return true;
         }}
         return false;
      }}

      override public function update() : void
      {{
         if (m_projCooldown > 0) m_projCooldown--;
         try
         {{
            var anim:String = getCurrentAnimation();
            if (anim != m_lastAnim)
            {{
               m_lastAnim = anim;
               m_animTicks = 0;
               m_prevFrame = 0;
            }}
            else
            {{
               m_animTicks++;
            }}
            var rec:Object = Main.characterRecord();
            var act:Object = (rec && rec.roaActions && anim) ? rec.roaActions[anim] : null;
            if (act)
            {{
               if (m_animTicks == 0 && act.sfx)
               {{
                  try {{ SSF2API.playSound(String(act.sfx)); }} catch (sfxErr:*) {{}}
               }}
               if (act.impTick !== undefined && m_animTicks == int(act.impTick))
               {{
                  var dir:Number = isFacingRight() ? 1 : -1;
                  if (act.impVx !== undefined) setXSpeed(Number(act.impVx) * dir);
                  if (act.impVy !== undefined)
                  {{
                     var vy:Number = Number(act.impVy);
                     if (vy < -4) forceOffGround();
                     setYSpeed(vy);
                  }}
               }}
               if (act.projSlot && m_animTicks == int(act.projTick || 0))
               {{
                  fireRoaProjectile(String(act.projSlot));
               }}
            }}
            var mc:MovieClip = getMC();
            var st:MovieClip = (mc && (""stance"" in mc)) ? (mc[""stance""] as MovieClip) : null;
            var curFr:int = st ? st.currentFrame : 0;
            var wrapped:Boolean = (st != null && m_prevFrame > 1 && curFr < m_prevFrame);
            m_prevFrame = curFr;
            var oneShot:Boolean = isOneShotAnim(anim) || (anim == ""crash"" && getState() == 27);
            var timedOut:Boolean = (st != null && oneShot && st.totalFrames > 0 && m_animTicks >= 1 && (curFr >= st.totalFrames || wrapped || m_animTicks >= Math.max(2, st.totalFrames)));
            var attackFailSafe:Boolean = (inState(9) && m_animTicks >= Math.max((st ? st.totalFrames : 24) + 2, 48));
            if (timedOut || attackFailSafe)
            {{
               if (inState(9)) endAttack(); // 9 = CState.ATTACKING
               else toIdle();
               m_lastAnim = """";
               m_animTicks = 0;
               m_prevFrame = 0;
            }}
         }}
         catch (e:*) {{}}
      }}

      public function fireNeutralSpecial() : void
      {{
         fireRoaProjectile(""nspec"");
      }}

      public function fireRoaProjectile(slot:String) : void
      {{
         if (m_projCooldown > 0) return;
         var rec:Object = Main.characterRecord();
         if (!rec || !rec.pData || !rec.pData[slot]) return;
         var pd:Object = rec.pData[slot];
         this.fireProjectile(slot, Number(pd.xoffset || 32), Number(pd.yoffset || -40));
         m_projCooldown = 25;
      }}
   }}
}}";

        private static string BuildProjExtAs() => $@"package
{{
   public class {TemplatePlaceholderId}_Proj extends SSF2Projectile
   {{
      private var m_life:int = 90;

      public function {TemplatePlaceholderId}_Proj(api:*)
      {{
         super(api);
      }}

      override public function initialize() : void
      {{
         var st:Object = null;
         try {{ st = getProjectileStat(""time_max""); }} catch (e:*) {{ st = null; }}
         m_life = st ? int(st) : 90;
         var xs:Number = 9;
         var ys:Number = 0;
         try {{ xs = Number(getProjectileStat(""xspeed"") || 9); }} catch (e2:*) {{}}
         try {{ ys = Number(getProjectileStat(""yspeed"") || 0); }} catch (e3:*) {{}}
         setXSpeed(xs);
         setYSpeed(ys);
      }}

      override public function update() : void
      {{
         m_life--;
         if (m_life <= 0) destroy();
      }}
   }}
}}";

        private static string BuildProjMcAs(string className) => $@"package
{{
   import flash.display.MovieClip;

   public dynamic class {className} extends MovieClip
   {{
      public function {className}()
      {{
         super();
      }}
   }}
}}";
    }
}
