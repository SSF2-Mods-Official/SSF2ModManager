namespace SSF2ModManager.Services.StagePorting
{
    public static partial class ExternalStageCompiler
    {
        private static string BuildTemplateRoaGmlVmClass() => @"package
{
   import flash.display.Bitmap;
   import flash.display.BitmapData;
   import flash.display.DisplayObject;
   import flash.display.MovieClip;
   import flash.display.Shape;
   import flash.display.Sprite;
   import flash.geom.ColorTransform;
   import flash.geom.Matrix;
   import flash.geom.Rectangle;

   public class RoaGmlVm
   {
      private var m_root:*;
      private var m_cfg:Object;
      private var m_prog:Object;
      private var m_scripts:Object;
      private var m_funcs:Object;
      private var m_sprites:Object;
      private var m_markers:Object;
      private var m_useAether:Boolean;
      private var m_roomW:Number = 1280;
      private var m_roomH:Number = 704;
      private var m_gmlRoomH:Number = 704;
      private var m_gmlScale:Number = 1.0;

      private var m_main:Object;
      private var m_articles:Array = [];
      private var m_hitboxes:Array = [];
      private var m_hitfx:Array = [];
      private var m_procFx:Array = [];
      private var m_hitboxTemplates:Object = {};
      private var m_nextId:int = 100;
      private var m_ticks60:int = -1;

      private var m_selfStack:Array = [];
      private var m_otherStack:Array = [];
      private var m_localStack:Array = [];
      private var m_loopDepth:int = 0;
      private var m_flow:int = 0; // 0=none, 1=break, 2=continue, 3=exit/return
      private var m_retVal:* = null;

      private var m_drawAlpha:Number = 1.0;
      private var m_fogEnabled:Boolean = false;
      private var m_fogColor:uint = 0xFFFFFF;
      private var m_depthLayers:Object = {};
      private var m_depthLayerList:Array = [];
      private var m_bmpPool:Array = [];
      private var m_bmpUsed:int = 0;
      private var m_shapePool:Array = [];
      private var m_shapeUsed:int = 0;
      private var m_drawTarget:MovieClip;
      private var m_dynPlats:Object = {};
      private var m_dynPlatPools:Object = {};
      private var m_playerPool:Array = [];
      private var m_playerWasDead:Object = {};
      private var m_playerLastLiveY:Object = {};
      private var m_playerWasKo:Object = {};
      private var m_playerHitLock:Object = {};
      private var m_hspArticles:Object = {};
      private var m_prevRawTimer:int = -1;
      private var m_isCountdownTimer:Boolean = false;
      private var m_camX:Number = 0;
      private var m_camY:Number = 0;
      private var m_lastRenderCamX:Number = -999999;
      private var m_lastRenderCamY:Number = -999999;
      private var m_hasParallaxArticles:Boolean = false;
      private var m_mat:Matrix = new Matrix();
      private var m_ct:ColorTransform = new ColorTransform();
      private var m_identMat:Matrix = new Matrix();
      private var m_identCt:ColorTransform = new ColorTransform();
      private var m_errCount:int = 0;
      private var m_muted:Boolean = false;
      private var m_isCrusade:Boolean = false;
      private var m_global:Object = {};
      private var m_gameControl:Object = { camera_mode: 0 };
      private var m_crusadeInstances:Array = [];
      private var m_crusadeSprites:Object = {};
      private var m_crusadeSounds:Object = {};
      private var m_prevPlayerPos:Object = {};
      private var m_crusadeCenterX:Number = 0;
      private var m_crusadeCenterY:Number = 0;
      private var m_eventUserDepth:int = 0;
      private var m_lowQuality:Boolean = false;
      private var m_qualityTick:int = 0;
      private var m_hadCrusadeDraw:Boolean = false;

      public function RoaGmlVm(root:*, cfg:Object, useAether:Boolean)
      {
         m_root = root;
         m_cfg = cfg;
         m_useAether = useAether;
         m_prog = cfg.roaGml || {};
         m_isCrusade = (String(m_prog.flavor || """") == ""crusade"");
         m_scripts = m_prog.scripts || {};
         m_funcs = m_prog.functions || {};
         m_sprites = cfg.roaSprites || {};
         m_markers = m_prog.markers || {};
         m_roomW = Number(m_prog.roomW || 1280);
         m_roomH = Number(m_prog.roomH || 704);
         m_gmlRoomH = Number(m_prog.gmlRoomH || m_roomH);
         m_gmlScale = Number(m_prog.gmlScale || 1.0);
         m_crusadeCenterX = Number(m_prog.centerX || (m_roomW * 0.5));
         m_crusadeCenterY = Number(m_prog.centerY || (m_roomH * 0.5));
         m_crusadeSprites = m_prog.crusadeSprites || {};
         m_crusadeSounds = m_prog.crusadeSounds || {};
         var ha:Array = m_prog.hspArticles as Array;
         if (ha)
         {
            var hi:int = 0;
            for (hi = 0; hi < ha.length; hi++) m_hspArticles[int(ha[hi])] = true;
         }

         m_main = {
            _uid: 1,
            kind: ""main"",
            x: 0,
            y: 0
         };
         m_main.id = m_main;

         var plats:Array = SSF2API.getPlatforms();
         var i:int = 0;
         for (i = 0; i < plats.length; i++)
         {
            var pl:* = plats[i];
            var mc:* = pl ? pl.getMC() : null;
            if (mc && mc.dynPlatKey)
            {
               var dk:String = String(mc.dynPlatKey);
               m_dynPlats[dk] = pl;
               var hashIdx:int = dk.indexOf(""#"");
               if (hashIdx > 0)
               {
                  var bk:String = dk.substring(0, hashIdx);
                  if (!m_dynPlatPools[bk]) m_dynPlatPools[bk] = [];
                  (m_dynPlatPools[bk] as Array).push({ pl: pl, inUse: false });
               }
            }
         }
      }

      public function init() : void
      {
         try
         {
            if (m_isCrusade)
            {
               initCrusade();
               return;
            }
            if (m_scripts.load) execScript(m_scripts.load, m_main);
            if (m_scripts.hitbox_init) execScript(m_scripts.hitbox_init, m_main);

            var preCreated:Array = [];
            var objs:Array = m_prog.objects as Array;
            var i:int = 0;
            if (objs)
            {
               for (i = 0; i < objs.length; i++)
               {
                  var o:Object = objs[i];
                  var lay:int = int(o.layouts || 0);
                  if (!m_useAether && lay == 1) continue;
                  if (m_useAether && lay == 2) continue;

                  var inst:Object = makeArticle(int(o.article), Number(o.x), Number(o.y));
                  inst.depth = Number(o.depth || 0);
                  inst.image_alpha = Number(o.alpha !== undefined ? o.alpha : 1);
                  inst.image_index = Number(o.image || 0);
                  inst.parallax_x = Number(o.parX || 0);
                  inst.parallax_y = Number(o.parY || 0);
                  inst.objType = int(o.type || 0);
                  if (o.args is Array)
                  {
                     inst.spawn_variables = (o.args as Array).concat();
                  }
                  if ((inst.objType == 1 || inst.objType == 2) && o.instKey)
                  {
                     var dp:* = m_dynPlats[String(o.instKey)];
                     if (dp)
                     {
                        inst.dynPlat = dp;
                     }
                  }
                  preCreated.push(inst);
               }
            }

            if (m_scripts.init) execScript(m_scripts.init, m_main);

            for (i = 0; i < preCreated.length; i++)
            {
               var art:Object = preCreated[i];
               if (!art || art.destroyed) continue;
               var initAst:Array = m_scripts[""article_"" + art.num + ""_init""] as Array;
               if (initAst) execScript(initAst, art);
               syncArticlePlatform(art);
            }

            stepOne60fps();
            renderFrame();
         }
         catch (e:*)
         {
            if (m_errCount < 5) { m_errCount++; try { SSF2API.print(""[roa_vm] init err: "" + e); } catch (pe:*) {} }
         }
      }

      public function stepAndDraw(camX:Number, camY:Number) : void
      {
         m_camX = camX;
         m_camY = camY;
         if (m_qualityTick++ % 30 == 0)
         {
            try
            {
               var qs:Object = SSF2API.getQualitySettings();
               m_lowQuality = Boolean(qs && (qs.stage_effects == ""disabled"" || qs.stage_effects === false));
            }
            catch (qerr:*) {}
         }
         try
         {
            var sub:int = 0;
            for (sub = 0; sub < 2; sub++)
            {
               stepOne60fps();
            }
            renderFrame();
         }
         catch (e:*)
         {
            m_errCount++;
            if (m_errCount <= 5) { try { SSF2API.print(""[roa_vm] step err: "" + e); } catch (pe:*) {} }
            if (m_errCount >= 10) { m_muted = true; }
         }
      }

      public function reRenderParallax(camX:Number, camY:Number) : void
      {
         if (!m_hasParallaxArticles) return;
         if (Math.abs(camX - m_lastRenderCamX) < 0.5 && Math.abs(camY - m_lastRenderCamY) < 0.5) return;
         m_camX = camX;
         m_camY = camY;
         try
         {
            renderFrame();
         }
         catch (e:*)
         {
         }
      }

      private function initCrusade() : void
      {
         var ig:Object = m_prog.initGlobals as Object;
         var k:String;
         if (ig)
         {
            for (k in ig) m_global[k] = cloneJsonVal(ig[k]);
         }
         m_global.gs_hazard = m_useAether ? 1 : 0;
         var iself:Object = m_prog.initSelf as Object;
         if (iself)
         {
            for (k in iself) m_main[k] = cloneJsonVal(iself[k]);
         }
         m_main.objKind = ""obj_stage_bg"";
         // obj_game_control mirrors the stage's death/camera bounds (leaf/projectile cleanup scripts read death_d etc.)
         var gcKeys:Array = [""death_l"", ""death_r"", ""death_u"", ""death_d"", ""camera_boundary_l"", ""camera_boundary_r"", ""camera_boundary_u"", ""camera_boundary_d""];
         for (var gci:int = 0; gci < gcKeys.length; gci++)
         {
            var gk:String = String(gcKeys[gci]);
            if (gk in m_main) m_gameControl[gk] = Number(m_main[gk]);
         }
         if (!(""death_d"" in m_gameControl)) m_gameControl.death_d = 100000;
         if (!(""death_u"" in m_gameControl)) m_gameControl.death_u = -100000;
         if (!(""death_l"" in m_gameControl)) m_gameControl.death_l = -100000;
         if (!(""death_r"" in m_gameControl)) m_gameControl.death_r = 100000;
         m_main.mode = 0;
         m_main.timer_speed = 1;
         m_main.visible = 0;
         m_main.destroyed = false;
         m_crusadeInstances.push(m_main);
         stepOne60fps();
         renderFrame();
      }

      private function cloneJsonVal(v:*) : *
      {
         if (v is Array)
         {
            var a:Array = v as Array;
            var out:Array = [];
            for (var i:int = 0; i < a.length; i++) out.push(cloneJsonVal(a[i]));
            return out;
         }
         return v;
      }

      private function stepOne60fps() : void
      {
         m_ticks60++;
         if (m_isCrusade)
         {
            stepCrusade60fps();
            return;
         }
         var gtNow:* = SSF2API.getGameTimer();
         var rawNow:int = gtNow ? int(gtNow.getCurrentTime()) : 0;
         if (m_prevRawTimer > 0 && rawNow < m_prevRawTimer) m_isCountdownTimer = true;
         m_prevRawTimer = rawNow;
         if (m_muted) return;
         if (m_scripts.update) execScript(m_scripts.update, m_main);

         var activeSolidMask:Object = (m_useAether && m_cfg && m_cfg.aetherLayout && m_cfg.aetherLayout.solidMask)
            ? m_cfg.aetherLayout.solidMask
            : (m_cfg ? m_cfg.solidMask : null);
         var activePlatMasks:Array = (m_useAether && m_cfg && m_cfg.aetherLayout && m_cfg.aetherLayout.platMasks)
            ? (m_cfg.aetherLayout.platMasks as Array)
            : (m_cfg && m_cfg.platMasks ? (m_cfg.platMasks as Array) : null);

         var i:int = 0;
         for (i = 0; i < m_articles.length; i++)
         {
            var a:Object = m_articles[i];
            if (!a || a.destroyed) continue;
            if (a.hitpause)
            {
               a.hitstop = Number(a.hitstop || 0) - 1;
            }
            else
            {
               var prevAx:Number = Number(a.x || 0);
               var prevAy:Number = Number(a.y || 0);
               var ahsp:Number = Number(a.hsp || 0);
               var avsp:Number = Number(a.vsp || 0);
               a.x = prevAx + ahsp;
               if (ahsp != 0 && !Boolean(a.ignores_walls) && activeSolidMask)
               {
                  var edgeX:Number = ahsp > 0 ? getBbox(a, 1) : getBbox(a, 0);
                  var midY:Number = (getBbox(a, 2) + getBbox(a, 3)) * 0.5;
                  if (hitsTerrainAt(edgeX, midY, false, activeSolidMask, activePlatMasks))
                  {
                     a.x = prevAx;
                     a.hsp = 0;
                  }
               }
               var prevFeetY:Number = getBbox(a, 3) + 1;
               a.y = prevAy + avsp;
               if (Boolean(a.can_be_grounded) && (activeSolidMask || activePlatMasks))
               {
                  var feetY:Number = getBbox(a, 3) + 1;
                  var footX:Number = (getBbox(a, 0) + getBbox(a, 1)) * 0.5;
                  var hitGround:Boolean = false;
                  if (avsp >= 0)
                  {
                     hitGround = hitsTerrainAt(footX, feetY, false, activeSolidMask, activePlatMasks);
                     if (!hitGround && activePlatMasks && !hitsTerrainAt(footX, prevFeetY - 2, true, null, activePlatMasks))
                     {
                        hitGround = hitsTerrainAt(footX, feetY, true, null, activePlatMasks);
                     }
                  }
                  if (hitGround)
                  {
                     var stepUp:int = 0;
                     while (stepUp < 16 && hitsTerrainAt(footX, getBbox(a, 3), false, activeSolidMask, activePlatMasks))
                     {
                        a.y = Number(a.y) - 1;
                        stepUp++;
                     }
                     a.vsp = 0;
                     a.free = 0;
                  }
                  else
                  {
                     var onFloor:Boolean = avsp == 0 && hitsTerrainAt(footX, feetY + 1, true, activeSolidMask, activePlatMasks);
                     a.free = onFloor ? 0 : 1;
                  }
               }
               if (Number(a.image_speed || 0) != 0)
               {
                  a.image_index = Number(a.image_index || 0) + Number(a.image_speed);
               }
            }
            var updAst:Array = m_scripts[""article_"" + a.num + ""_update""] as Array;
            if (updAst) execScript(updAst, a);
            if (!a.destroyed)
            {
               syncArticlePlatform(a);
               checkArticleHit(a);
            }
         }
         compactDestroyed(m_articles);

         for (i = 0; i < m_hitboxes.length; i++)
         {
            var hb:Object = m_hitboxes[i];
            if (!hb) continue;
            if (hb.destroyed)
            {
               hb.deadAck = true;
               continue;
            }
            hb.hitbox_timer = int(hb.hitbox_timer || 0) + 1;
            if (Number(hb.grav || 0) != 0)
            {
               hb.vsp = Number(hb.vsp || 0) + Number(hb.grav);
            }
            if (Number(hb.air_friction || 0) > 0 && Number(hb.hsp || 0) != 0)
            {
               var af:Number = Number(hb.air_friction);
               if (Math.abs(Number(hb.hsp)) <= af) hb.hsp = 0;
               else hb.hsp = Number(hb.hsp) - (Number(hb.hsp) > 0 ? af : -af);
            }
            hb.x = Number(hb.x || 0) + Number(hb.hsp || 0);
            hb.y = Number(hb.y || 0) + Number(hb.vsp || 0);
            var life:int = int(hb.length || 60);
            if (hb.hitbox_timer >= life)
            {
               if (int(hb.hitbox_type) == 2 && hb.destroy_fx)
               {
                  spawnExplosionOrFx(Number(hb.x || 0), Number(hb.y || 0), hb.destroy_fx, 0xFFAA33);
               }
               hb.destroyed = true;
               continue;
            }
            if (int(hb.hitbox_type) == 2 && (int(hb.ground_behavior) <= 0 || int(hb.wall_behavior) == 0))
            {
               var psx:Number = (Number(hb.x || 0) - m_roomW * 0.5) * m_gmlScale;
               var psy:Number = (Number(hb.y || 0) - m_roomH * 0.5) * m_gmlScale;
               var hitTerrain:Boolean = activeSolidMask && StagePackRuntime.hitMaskSolid(activeSolidMask, psx, psy);
               if (!hitTerrain && activePlatMasks && int(hb.ground_behavior) <= 0 && Number(hb.vsp || 0) > 0)
               {
                  var pmi:int = 0;
                  for (pmi = 0; pmi < activePlatMasks.length; pmi++)
                  {
                     if (StagePackRuntime.hitMaskSolid(activePlatMasks[pmi], psx, psy))
                     {
                        hitTerrain = true;
                        break;
                     }
                  }
               }
               if (hitTerrain)
               {
                  spawnExplosionOrFx(Number(hb.x || 0), Number(hb.y || 0), hb.destroy_fx || hb.hit_effect, 0xFFAA33);
                  hb.destroyed = true;
                  continue;
               }
            }
            checkHitboxPlayers(hb);
         }
         compactDeadHitboxes(m_hitboxes);

         for (i = 0; i < m_hitfx.length; i++)
         {
            var fx:Object = m_hitfx[i];
            if (!fx || fx.destroyed) continue;
            fx.timer = int(fx.timer || 0) + 1;
            fx.x = Number(fx.x || 0) + Number(fx.hsp || 0);
            fx.y = Number(fx.y || 0) + Number(fx.vsp || 0);
            if (fx.timer >= int(fx.length || 18))
            {
               fx.destroyed = true;
            }
         }
         compactDestroyed(m_hitfx);
         for (i = 0; i < m_procFx.length; i++)
         {
            var pfx:Object = m_procFx[i];
            if (!pfx || pfx.destroyed) continue;
            pfx.timer = int(pfx.timer || 0) + 1;
            if (pfx.timer >= int(pfx.length || 12)) pfx.destroyed = true;
         }
         compactDestroyed(m_procFx);

         if (m_scripts.player_death)
         {
            var dChars:Array = SSF2API.getCharacters();
            var dPlayers:Array = buildPlayersList();
            var db:Object = m_cfg ? m_cfg.deathBounds : null;
            var dbLeft:Number = db ? Number(db.x) : -600;
            var dbTop:Number = db ? Number(db.y) : -450;
            var dbRight:Number = db ? (Number(db.x) + Number(db.w)) : 600;
            var dbBot:Number = db ? (Number(db.y) + Number(db.h)) : 450;
            for (i = 0; i < dChars.length; i++)
            {
               var dch:* = dChars[i];
               if (!dch || i >= dPlayers.length) continue;
               var sx:Number = Number(dch.getX());
               var sy:Number = Number(dch.getY());
               var prevY:Number = (i in m_playerLastLiveY) ? Number(m_playerLastLiveY[i]) : sy;
               var deadState:Boolean = Boolean(dch.inState(CState.DEAD));
               var outBounds:Boolean = (sy <= dbTop + 45 || sy >= dbBot - 45 || sx <= dbLeft + 45 || sx >= dbRight - 45);
               var respawnSnap:Boolean = Math.abs(sy - prevY) > 180 && (prevY <= dbTop + 140 || prevY >= dbBot - 140);
               var isKo:Boolean = deadState || outBounds || respawnSnap;
               if (isKo && !m_playerWasKo[i])
               {
                  var refY:Number = (deadState || respawnSnap) ? prevY : sy;
                  var koObj:Object = {};
                  var pk:String;
                  for (pk in dPlayers[i]) koObj[pk] = dPlayers[i][pk];
                  if (refY >= dbBot - 160 || refY > 120) koObj.y = m_roomH + 2000;
                  else if (refY <= dbTop + 160 || refY < -120) koObj.y = -2000;
                  m_main.hit_player_obj = koObj;
                  execScript(m_scripts.player_death, m_main);
                  m_playerWasKo[i] = true;
               }
               else if (!deadState && sy > dbTop + 120 && sy < dbBot - 120 && sx > dbLeft + 120 && sx < dbRight - 120)
               {
                  m_playerWasKo[i] = false;
                  m_playerLastLiveY[i] = sy;
               }
               m_playerWasDead[i] = deadState;
            }
         }
      }

      private function getDepthLayer(d:Number) : MovieClip
      {
         var q:int = int(Math.round(d * 10));
         var key:String = (d < 0 ? ""fg_"" : ""bg_"") + q;
         var existing:MovieClip = m_depthLayers[key] as MovieClip;
         if (existing) return existing;

         var host:MovieClip = (d < 0)
            ? (m_root ? m_root.foreground : null)
            : (m_root ? m_root.background : null);
         var sp:MovieClip = new MovieClip();
         sp.mouseEnabled = false;
         sp.mouseChildren = false;
         sp.roaDepth = d;
         if (host)
         {
            var inserted:Boolean = false;
            var i:int = 0;
            for (i = 0; i < host.numChildren; i++)
            {
               var ch:DisplayObject = host.getChildAt(i);
               var mc:MovieClip = ch as MovieClip;
               if (!mc || !mc.visible) continue;
               var cd:Number = Number(mc.roaDepth);
               if (cd < d)
               {
                  host.addChildAt(sp, i);
                  inserted = true;
                  break;
               }
            }
            if (!inserted) host.addChild(sp);
         }
         m_depthLayers[key] = sp;
         m_depthLayerList.push(sp);
         return sp;
      }

      private function stepCrusade60fps() : void
      {
         m_global.gs_hazard = m_useAether ? 1 : 0;
         var players:Array = buildCrusadePlayers();
         var snap:Array = m_crusadeInstances.slice();
         var i:int = 0;
         for (i = 0; i < snap.length; i++)
         {
            var inst:Object = snap[i];
            if (!inst || inst.destroyed) continue;
            var okind:String = String(inst.objKind || """");
            if (okind == ""obj_stage_bg"")
            {
               if (m_scripts.crusade_step) execScript(m_scripts.crusade_step, inst);
            }
            else if (okind == ""obj_projectile"")
            {
               var scrName:String = String(inst.script || """");
               if (scrName && m_scripts[scrName]) execScript(m_scripts[scrName], inst);
               if (!inst.destroyed)
               {
                  checkCrusadeProjectileHit(inst, players);
                  if (!inst.no_destroy)
                  {
                     inst.timer = Number(inst.timer || 0) + 1;
                     if (inst.timer >= Number(inst.time || 120)) inst.destroyed = true;
                  }
               }
            }
            if (!inst.destroyed)
            {
               inst.x = Number(inst.x || 0) + Number(inst.hspeed || 0);
               inst.y = Number(inst.y || 0) + Number(inst.vspeed || 0);
               inst.image_index = Number(inst.image_index || 0) + Number(inst.image_speed || 0);
               if (okind == ""obj_spark"" && Number(inst.loop || 0) > 0)
               {
                  var sprObj:Object = resolveCrusadeSprite(inst.sprite_index);
                  var fc:int = sprObj ? int(sprObj.total || 1) : 1;
                  if (Number(inst.image_index) >= fc * Number(inst.loop)) inst.destroyed = true;
               }
            }
         }
         var kept:Array = [];
         for (i = 0; i < m_crusadeInstances.length; i++)
         {
            if (m_crusadeInstances[i] && !m_crusadeInstances[i].destroyed) kept.push(m_crusadeInstances[i]);
         }
         m_crusadeInstances = kept;
      }

      private function buildCrusadePlayers() : Array
      {
         var arr:Array = buildPlayersList();
         var i:int = 0;
         for (i = 0; i < arr.length; i++)
         {
            var pw:Object = arr[i];
            var pid:String = String(pw.player_id);
            var prev:Object = m_prevPlayerPos[pid];
            var cx:Number = Number(pw._ch.getX()) / m_gmlScale + m_crusadeCenterX;
            var cy:Number = Number(pw._ch.getY()) / m_gmlScale + m_crusadeCenterY;
            pw.x = cx;
            pw.y = cy;
            pw.hspeed = Number(pw._ch.getXSpeed()) / m_gmlScale;
            pw.vspeed = Number(pw._ch.getYSpeed()) / m_gmlScale;
            // Grounded fighters report a tiny positive Y speed from gravity; Crusade scripts treat vspeed > 0 as
            // falling onto me (e.g. Wiggler stomp), so clamp it while standing.
            if (!Boolean(pw.free) && pw.vspeed > 0) pw.vspeed = 0;
            pw.intangible = 0;
            pw.timer_speed = 1;
            pw.xprevious = prev ? Number(prev.x) : cx;
            pw.yprevious = prev ? Number(prev.y) : cy;
            m_prevPlayerPos[pid] = { x: cx, y: cy };
            pw.ignore_physics = 0;
            pw.actual_width = 32;
            pw.actual_height = 48;
            pw.state_type = Boolean(pw.free) ? ""air"" : ""stand"";
            try
            {
               var lbl:String = String(pw._ch.getMC().currentLabel || """").toLowerCase();
               if (lbl.indexOf(""hit"") >= 0 || lbl.indexOf(""tumble"") >= 0 || lbl.indexOf(""flinch"") >= 0) pw.state_type = ""air_flinch"";
            }
            catch (lerr:*) {}
         }
         return arr;
      }

      private function syncCrusadePlayerBack(pw:Object, prevX:Number, prevY:Number, prevHsp:Number = 0, prevVsp:Number = 0) : void
      {
         if (!pw || !pw._ch) return;
         try
         {
            var mc:* = pw._ch.getMC();
            if (Math.abs(Number(pw.x) - prevX) > 0.05)
            {
               var nx:Number = (Number(pw.x) - m_crusadeCenterX) * m_gmlScale;
               if (""setX"" in pw._ch) pw._ch.setX(nx);
               else if (mc) mc.x = nx;
            }
            if (Math.abs(Number(pw.y) - prevY) > 0.05)
            {
               var ny:Number = (Number(pw.y) - m_crusadeCenterY) * m_gmlScale;
               if (""setY"" in pw._ch) pw._ch.setY(ny);
               else if (mc) mc.y = ny;
            }
            if (Math.abs(Number(pw.hspeed) - prevHsp) > 0.05 && (""setXSpeed"" in pw._ch))
            {
               pw._ch.setXSpeed(Number(pw.hspeed) * m_gmlScale);
            }
            if (Math.abs(Number(pw.vspeed) - prevVsp) > 0.05 && (""setYSpeed"" in pw._ch))
            {
               pw._ch.setYSpeed(Number(pw.vspeed) * m_gmlScale);
            }
         }
         catch (serr:*) {}
      }

      private function resolveCrusadeSprite(sprVal:*) : Object
      {
         if (!sprVal) return null;
         if (sprVal is Object && !(sprVal is Number) && !(sprVal is int) && sprVal.chunks) return sprVal;
         var k:String = m_crusadeSprites[String(int(sprVal))];
         return k ? m_sprites[k] : null;
      }

      private function checkCrusadeProjectileHit(proj:Object, players:Array) : void
      {
         if (!proj || proj.destroyed || Number(proj.damage || 0) <= 0) return;
         // Crusade convention: hit >= 2 marks purely visual projectiles (e.g. falling leaves) that never hurt players
         if (Number(proj.hit || 0) >= 2) return;
         var px:Number = (Number(proj.x || 0) - m_crusadeCenterX) * m_gmlScale;
         var py:Number = (Number(proj.y || 0) - m_crusadeCenterY) * m_gmlScale;
         var hw:Number = Math.max(18, Number(proj.hitW || 28) * m_gmlScale * 0.5);
         var hh:Number = Math.max(22, Number(proj.hitH || 28) * m_gmlScale * 0.5);
         var i:int = 0;
         for (i = 0; i < players.length; i++)
         {
            var pw:Object = players[i];
            if (!pw || !pw._ch || pw.isDead) continue;
            if (proj.only_hit && proj.only_hit != pw && proj.only_hit != pw.id) continue;
            var pid:String = String(pw.player_id);
            if (!proj._hitCd) proj._hitCd = {};
            if (int(proj._hitCd[pid] || 0) > m_ticks60) continue;
            var sx:Number = (Number(pw.x) - m_crusadeCenterX) * m_gmlScale;
            var sy:Number = (Number(pw.y) - m_crusadeCenterY) * m_gmlScale;
            if (Math.abs(sx - px) <= hw + 14 && Math.abs((sy - 20) - (py - hh * 0.5)) <= hh + 20)
            {
               proj._hitCd[pid] = m_ticks60 + 14;
               var crCh:* = pw._ch;
               var crTook:Boolean = false;
               try
               {
                  if (""takeDamage"" in crCh)
                  {
                     crTook = crCh.takeDamage({
                        player_id: -1,
                        team_id: -1,
                        damage: Math.max(0.5, Number(proj.damage || 5)),
                        direction: ((Number(proj.angle || 45) % 360) + 360) % 360,
                        power: Math.min(180, Math.max(25, Number(proj.kbg || 2) * 18)),
                        kbConstant: Math.min(140, Math.max(30, Number(proj.bkb || 5) * 8)),
                        reversableAngle: false,
                        hasEffect: true,
                        hitStun: int(Math.max(6, Number(proj.hitstun || 10)))
                     }, null, null);
                  }
               }
               catch (crErr:*) { crTook = false; }
               if (crTook) continue;
               try
               {
                  var ch:* = pw._ch;
                  var dmg:Number = Number(proj.damage || 5);
                  if (""addDamage"" in ch) ch.addDamage(dmg);
                  var angRad:Number = Number(proj.angle || 45) * Math.PI / 180.0;
                  var kb:Number = Math.max(4, Number(proj.bkb || 5) + Number(proj.kbg || 2) * 0.8);
                  var vx:Number = Math.cos(angRad) * kb;
                  var vy:Number = -Math.sin(angRad) * kb;
                  if (""setXSpeed"" in ch) ch.setXSpeed(vx);
                  if (""setYSpeed"" in ch) ch.setYSpeed(vy);
                  if (""toState"" in ch) ch.toState(13);
                  if (""playSound"" in ch) ch.playSound(""hit_medium"");
               }
               catch (herr:*) {}
            }
         }
      }

      private function renderFrame() : void
      {
         if (m_isCrusade)
         {
            renderCrusadeFrame();
            return;
         }
         var di:int = 0;
         for (di = 0; di < m_depthLayerList.length; di++)
         {
            var dsp:MovieClip = m_depthLayerList[di] as MovieClip;
            while (dsp.numChildren > 0) dsp.removeChildAt(0);
         }
         m_bmpUsed = 0;
         m_shapeUsed = 0;
         if (m_muted) return;

         var drawList:Array = [];
         m_lastRenderCamX = m_camX;
         m_lastRenderCamY = m_camY;
         var hasPar:Boolean = false;
         var i:int = 0;
         for (i = 0; i < m_articles.length; i++)
         {
            var a:Object = m_articles[i];
            if (!a || a.destroyed || a.visible === false || a.visible === 0) continue;
            if (Number(a.parallax_x || 0) != 0 || Number(a.parallax_y || 0) != 0) hasPar = true;
            if (a.objType == 0 && Number(a.hsp || 0) == 0 && Number(a.vsp || 0) == 0 && (Number(a.x || 0) <= 32 || Number(a.x || 0) >= m_roomW - 32) && m_hspArticles[a.num]) continue;
            drawList.push({ kind: ""art"", depth: Number(a.depth || 0), obj: a });
         }
         m_hasParallaxArticles = hasPar;
         for (i = 0; i < m_hitboxes.length; i++)
         {
            var hb:Object = m_hitboxes[i];
            if (!hb || hb.destroyed || !hb.sprite_index) continue;
            drawList.push({ kind: ""hb"", depth: Number(hb.depth || 5), obj: hb });
         }
         for (i = 0; i < m_hitfx.length; i++)
         {
            var fx:Object = m_hitfx[i];
            if (!fx || fx.destroyed || !fx.sprite_index) continue;
            drawList.push({ kind: ""fx"", depth: Number(fx.depth || 0), obj: fx });
         }
         drawList.sortOn(""depth"", Array.NUMERIC | Array.DESCENDING);

         for (i = 0; i < drawList.length; i++)
         {
            var item:Object = drawList[i];
            m_drawTarget = getDepthLayer(Number(item.depth || 0));
            m_drawAlpha = 1.0;
            m_fogEnabled = false;

            if (item.kind == ""art"")
            {
               var art:Object = item.obj;
               var spr:Object = art.sprite_index as Object;
               if (spr && spr.name && spr.name != ""empty"" && spr.name != ""empty_sprite"")
               {
                  var sx:Number = Number(art.image_xscale !== undefined ? art.image_xscale : 1);
                  var sy:Number = Number(art.image_yscale !== undefined ? art.image_yscale : 1);
                  var al:Number = Number(art.image_alpha !== undefined ? art.image_alpha : 1);
                  var px:Number = Number(art.x || 0) - (m_camX / m_gmlScale) * Number(art.parallax_x || 0);
                  var py:Number = Number(art.y || 0) - (m_camY / m_gmlScale) * Number(art.parallax_y || 0);
                  drawSpriteExt(spr, Number(art.image_index || 0), px, py, sx, sy, Number(art.image_angle || 0), 0xFFFFFF, al);
               }
               var drawAst:Array = m_scripts[""article_"" + art.num + ""_draw""] as Array;
               if (drawAst) execScript(drawAst, art);
               var postAst:Array = m_scripts[""article_"" + art.num + ""_post_draw""] as Array;
               if (postAst) execScript(postAst, art);
            }
            else if (item.kind == ""hb"")
            {
               var h:Object = item.obj;
               if (h.sprite_index)
               {
                  h.image_index = Number(h.image_index || 0) + Number(h.img_spd || 0.25);
                  drawSpriteExt(h.sprite_index, Number(h.image_index || 0), Number(h.x || 0), Number(h.y || 0), Number(h.image_xscale || 2), Number(h.image_yscale || 2), Number(h.image_angle || 0), 0xFFFFFF, Number(h.image_alpha !== undefined ? h.image_alpha : 1));
               }
            }
            else if (item.kind == ""fx"")
            {
               var f:Object = item.obj;
               var fi:Number = (Number(f.timer || 0) / Math.max(1, Number(f.length || 18))) * Number(f.sprite_index.total || 1);
               var fsx:Number = Number(f.image_xscale !== undefined ? f.image_xscale : 1) * Number(f.spr_dir || 1);
               var fsy:Number = Number(f.image_yscale !== undefined ? f.image_yscale : 1);
               drawSpriteExt(f.sprite_index, fi, Number(f.x || 0), Number(f.y || 0), fsx, fsy, 0, 0xFFFFFF, 1);
            }
         }
         if (m_scripts.post_draw)
         {
            m_drawTarget = getDepthLayer(-100);
            execScript(m_scripts.post_draw, m_main);
         }
         if (m_procFx.length > 0)
         {
            var fxLayer:MovieClip = getDepthLayer(-90);
            for (i = 0; i < m_procFx.length; i++)
            {
               var pfx:Object = m_procFx[i];
               if (!pfx || pfx.destroyed) continue;
               var tFrac:Number = Number(pfx.timer || 0) / Math.max(1, Number(pfx.length || 12));
               var rad:Number = (10 + tFrac * 26) * m_gmlScale;
               var fsh:Shape = allocShape();
               fsh.x = (Number(pfx.x || 0) - m_roomW * 0.5) * m_gmlScale;
               fsh.y = (Number(pfx.y || 0) - m_roomH * 0.5) * m_gmlScale;
               fsh.graphics.lineStyle(Math.max(1.5, 4 * (1 - tFrac)), uint(pfx.color || 0xFFAA33), Math.max(0.1, 1 - tFrac));
               fsh.graphics.beginFill(uint(pfx.color || 0xFFAA33), Math.max(0.05, 0.45 * (1 - tFrac)));
               fsh.graphics.drawCircle(0, 0, rad);
               fsh.graphics.endFill();
               fxLayer.addChild(fsh);
            }
         }
      }

      private function renderCrusadeFrame() : void
      {
         var anyDrawable:Boolean = false;
         var i:int = 0;
         for (i = 0; i < m_crusadeInstances.length; i++)
         {
            var chk:Object = m_crusadeInstances[i];
            if (!chk || chk.destroyed || chk.visible === false || chk.visible === 0) continue;
            if (m_lowQuality && String(chk.objKind || """") == ""obj_spark"") continue;
            if (resolveCrusadeSprite(chk.sprite_index)) { anyDrawable = true; break; }
         }
         if (!anyDrawable && !m_hadCrusadeDraw) return;

         var di:int = 0;
         for (di = 0; di < m_depthLayerList.length; di++)
         {
            var dsp:MovieClip = m_depthLayerList[di] as MovieClip;
            while (dsp.numChildren > 0) dsp.removeChildAt(0);
         }
         m_bmpUsed = 0;
         m_shapeUsed = 0;
         if (m_muted) return;
         m_hadCrusadeDraw = anyDrawable;
         if (!anyDrawable) return;

         for (i = 0; i < m_crusadeInstances.length; i++)
         {
            var inst:Object = m_crusadeInstances[i];
            if (!inst || inst.destroyed || inst.visible === false || inst.visible === 0) continue;
            if (m_lowQuality && String(inst.objKind || """") == ""obj_spark"") continue;
            var spr:Object = resolveCrusadeSprite(inst.sprite_index);
            if (!spr) continue;
            m_drawTarget = getDepthLayer(Number(inst.depth || 0));
            var sx:Number = Number(inst.x || 0) - m_crusadeCenterX + m_roomW * 0.5;
            var sy:Number = Number(inst.y || 0) - m_crusadeCenterY + m_roomH * 0.5;
            var ix:Number = Number(inst.image_xscale !== undefined ? inst.image_xscale : 1);
            var iy:Number = Number(inst.image_yscale !== undefined ? inst.image_yscale : 1);
            var ang:Number = Number(inst.image_angle || 0);
            var alp:Number = Number(inst.image_alpha !== undefined ? inst.image_alpha : 1);
            drawSpriteExt(spr, Number(inst.image_index || 0), sx, sy, ix, iy, ang, 0xFFFFFF, alp);
         }
      }

      private function releaseArticlePlatform(a:Object) : void
      {
         if (!a || !a.dynPlat) return;
         try
         {
            a.dynPlat.setY(30000);
            var rmc:* = a.dynPlat.getMC();
            if (rmc)
            {
               if (rmc.ledgeL) rmc.ledgeL.y = 30000;
               if (rmc.ledgeR) rmc.ledgeR.y = 30000;
            }
         }
         catch (e:*) {}
         if (a.dynPlatSlot)
         {
            a.dynPlatSlot.inUse = false;
            a.dynPlatSlot = null;
         }
         a.dynPlat = null;
      }

      private function syncArticlePlatform(a:Object) : void
      {
         if (!a || a.destroyed) return;
         if ((a.objType == 1 || a.objType == 2) && !a.dynPlat)
         {
            var pSpr:Object = (a.mask_index as Object) || (a.sprite_index as Object);
            if (pSpr && pSpr.name)
            {
               var pool:Array = m_dynPlatPools[String(pSpr.name).toLowerCase()] as Array;
               if (pool)
               {
                  var k:int = 0;
                  for (k = 0; k < pool.length; k++)
                  {
                     var slot:Object = pool[k];
                     if (!slot.inUse)
                     {
                        slot.inUse = true;
                        a.dynPlatSlot = slot;
                        a.dynPlat = slot.pl;
                        break;
                     }
                  }
               }
            }
         }
         var dp:* = a.dynPlat;
         if (!dp) return;
         var sx:Number = (Number(a.x || 0) - m_roomW * 0.5) * m_gmlScale;
         var sy:Number = (Number(a.y || 0) - m_roomH * 0.5) * m_gmlScale;
         try
         {
            dp.setX(sx);
            dp.setY(sy);
            var dpMC:* = dp.getMC();
            if (dpMC)
            {
               if (dpMC.ledgeL) { dpMC.ledgeL.x = sx + Number(dpMC.ledgeOffLX); dpMC.ledgeL.y = sy + Number(dpMC.ledgeOffY); }
               if (dpMC.ledgeR) { dpMC.ledgeR.x = sx + Number(dpMC.ledgeOffRX); dpMC.ledgeR.y = sy + Number(dpMC.ledgeOffY); }
            }
         }
         catch (e:*)
         {
         }
      }

      private function checkArticleHit(a:Object) : void
      {
         if (!a.is_hittable || a.destroyed) return;
         var hitAst:Array = m_scripts[""article_"" + a.num + ""_hit""] as Array;
         if (!hitAst) return;
         var chars:Array = SSF2API.getCharacters();
         var ax:Number = (Number(a.x || 0) - m_roomW * 0.5) * m_gmlScale;
         var ay:Number = (Number(a.y || 0) - m_roomH * 0.5) * m_gmlScale;
         var i:int = 0;
         for (i = 0; i < chars.length; i++)
         {
            var ch:* = chars[i];
            if (!ch || !ch.inState(CState.ATTACKING)) continue;
            var dx:Number = Math.abs(ch.getX() - ax);
            var dy:Number = Math.abs((ch.getY() - 28) - (ay - 28));
            if (dx < 52 * m_gmlScale && dy < 52 * m_gmlScale)
            {
               a.enemy_hitboxID = {
                  x: ch.getX() / m_gmlScale + m_roomW * 0.5,
                  y: (ch.getY() - 28) / m_gmlScale + m_roomH * 0.5,
                  player: i + 1,
                  hit_effect: 301,
                  sound_effect: ""sfx_blow_weak2"",
                  enemies: 0,
                  destroyed: false
               };
               execScript(hitAst, a);
               return;
            }
         }
      }

      private function checkHitboxPlayers(hb:Object) : void
      {
         var chars:Array = SSF2API.getCharacters();
         var hx:Number = (Number(hb.x || 0) - m_roomW * 0.5) * m_gmlScale;
         var hy:Number = (Number(hb.y || 0) - m_roomH * 0.5) * m_gmlScale;
         var hw:Number = Math.max(16, Number(hb.width || 24)) * m_gmlScale;
         var hh:Number = Math.max(16, Number(hb.height || 24)) * m_gmlScale;
         var i:int = 0;
         for (i = 0; i < chars.length; i++)
         {
            var pNum:int = i + 1;
            if (hb.can_hit && hb.can_hit[pNum] === 0) continue;
            if (hb.hitLock && hb.hitLock[pNum] > m_ticks60) continue;
            var ownerUid:int = (hb.owner && hb.owner._uid !== undefined) ? int(hb.owner._uid) : 0;
            var lockKey:String = pNum + "":"" + ownerUid + "":"" + int(hb.attack) + "":"" + int(hb.hbox_num);
            if (m_playerHitLock[lockKey] > m_ticks60) continue;
            var ch:* = chars[i];
            if (!ch || ch.getIntangibility() || ch.getInvincibility() || ch.getStandby()) continue;
            var cx:Number = ch.getX();
            var cy:Number = ch.getY() - 24;
            if (Math.abs(cx - hx) <= hw * 0.65 + 16 && Math.abs(cy - hy) <= hh * 0.65 + 24)
            {
               var lockUntil:int = m_ticks60 + int(hb.hit_lockout || 24);
               if (!hb.hitLock) hb.hitLock = {};
               hb.hitLock[pNum] = lockUntil;
               m_playerHitLock[lockKey] = lockUntil;
               var dmg:Number = (hb.damage !== undefined) ? Number(hb.damage) : 2;
               var bkb:Number = (hb.bkb !== undefined) ? Number(hb.bkb) : 4;
               var kbg:Number = (hb.kb_scale !== undefined) ? Number(hb.kb_scale) : 0.2;
               var ang:Number = (hb.angle !== undefined) ? Number(hb.angle) : 45;
               if (int(hb.angle_flipper) == 8)
               {
                  if (Number(hb.hsp || 0) < 0 && ang < 90) ang = 180 - ang;
               }
               else if (cx < hx && ang < 90)
               {
                  ang = 180 - ang;
               }
               var fxSpec:* = hb.hit_effect || hb.destroy_fx;
               var hasCustomFx:Boolean = isStruct(fxSpec) && Boolean(fxSpec.sprite);
               if (hasCustomFx)
               {
                  spawnExplosionOrFx(Number(hb.x || 0), Number(hb.y || 0), fxSpec, 0xFF8822);
               }
               var handledNpc:Boolean = false;
               if (m_scripts.npc_hit_player)
               {
                  var psList:Array = buildPlayersList();
                  if (i < psList.length)
                  {
                     psList[i]._pendingDmg = dmg;
                     m_main.my_hitboxID = hb;
                     m_main.hit_player_obj = psList[i];
                     m_main.hit_player = pNum;
                     execScript(m_scripts.npc_hit_player, m_main);
                     handledNpc = (int(psList[i]._applyState || 0) == 10 || int(psList[i]._applyState || 0) == 11);
                  }
               }
               if (!handledNpc)
               {
                  var kbPower:Number = Math.min(200, Math.max(15, bkb * 8 + kbg * 80));
                  var kbConst:Number = Math.min(180, Math.max(30, bkb * 10));
                  var atkObj:Object = {
                     player_id: -1,
                     team_id: -1,
                     damage: dmg,
                     direction: ang,
                     power: kbPower,
                     kbConstant: kbConst,
                     reversableAngle: false,
                     hasEffect: !hasCustomFx,
                     effect_id: hasCustomFx ? null : ""effect_hit2"",
                     effectSound: hb.sound_effect ? null : ""brawl_kick_m"",
                     hitLag: int(Math.max(1, Number(hb.hitpause || 3))),
                     xloc: hx,
                     yloc: hy
                  };
                  var took:Boolean = false;
                  try { took = ch.takeDamage(atkObj, null, new Rectangle(cx - 12, cy - 12, 24, 24)); } catch (tdErr:*) { took = false; }
                  if (!took)
                  {
                     if (dmg > 0)
                     {
                        ch.dealDamage(dmg);
                        ch.throbDamageCounter();
                     }
                     var pct:Number = ch.getDamage();
                     var kb:Number = Math.min(25, Math.max(2, bkb + (pct * 0.08 * kbg * 10)));
                     if (kb > 0.1)
                     {
                        ch.applyKnockback(kb, ang);
                     }
                     ch.forceHitStun(int(Math.max(8, kb * 1.4)));
                  }
               }
               if (hb.sound_effect) StagePackRuntime.playSfx(String(hb.sound_effect));
               if (int(hb.hitbox_type || 1) == 2)
               {
                  hb.destroyed = true;
                  return;
               }
            }
         }
      }

      private function makeArticle(num:int, x:Number, y:Number) : Object
      {
         var inst:Object = {
            _uid: m_nextId++,
            kind: ""art"",
            num: num,
            x: x,
            y: y,
            hsp: 0,
            vsp: 0,
            depth: 0,
            sprite_index: null,
            mask_index: null,
            image_index: 0,
            image_speed: 0,
            image_xscale: 1,
            image_yscale: 1,
            image_alpha: 1,
            image_angle: 0,
            spr_dir: 1,
            parallax_x: 0,
            parallax_y: 0,
            hitpause: false,
            hitstop: 0,
            visible: true,
            destroyed: false,
            spawn_variables: [0, 0, 0, 0, 0, 0, 0, 0]
         };
         inst.id = inst;
         m_articles.push(inst);
         return inst;
      }

      private function buildPlayersList() : Array
      {
         var chars:Array = SSF2API.getCharacters();
         var out:Array = [];
         var i:int = 0;
         for (i = 0; i < chars.length; i++)
         {
            var ch:* = chars[i];
            if (!ch) continue;
            var freeVal:Boolean = !ch.isOnGround();
            var inHit:Boolean = ch.inHitStun();
            var pw:Object = m_playerPool[i];
            if (!pw)
            {
               pw = {
                  _uid: 1000 + i,
                  kind: ""player"",
                  player: i + 1,
                  url: 0,
                  hitpause: false,
                  char_height: 54,
                  super_armor: false,
                  soft_armor: 0,
                  knockback_adj: 1,
                  has_airdodge: true,
                  has_walljump: true,
                  move_cooldown: [0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0],
                  clone: false,
                  custom_clone: false,
                  shield_down: false,
                  up_down: false,
                  down_down: false,
                  left_down: false,
                  right_down: false,
                  taunt_down: false,
                  up_stick_down: false,
                  down_stick_down: false,
                  left_stick_down: false,
                  right_stick_down: false
               };
               pw.id = pw;
               m_playerPool[i] = pw;
            }
            pw._ch = ch;
            pw.x = ch.getX() / m_gmlScale + m_roomW * 0.5;
            pw.y = ch.getY() / m_gmlScale + m_roomH * 0.5;
            pw.hsp = ch.getXSpeed() / m_gmlScale;
            pw.vsp = ch.getYSpeed() / m_gmlScale;
            pw.free = freeVal;
            pw.state = inHit ? 10 : (freeVal ? 13 : 0);
            pw.state_cat = inHit ? 1 : 0;
            pw.djumps = ch.getMidairJumpCount();
            pw._applyState = 0;
            out.push(pw);
         }
         return out;
      }

      private function syncPlayerBack(pw:Object, prevX:Number, prevY:Number, prevHsp:Number, prevVsp:Number, prevFree:Boolean, prevDj:int) : void
      {
         var ch:* = pw._ch;
         if (!ch) return;
         if (pw.x != prevX) ch.setX((Number(pw.x) - m_roomW * 0.5) * m_gmlScale);
         if (pw.y != prevY) ch.setY((Number(pw.y) - m_roomH * 0.5) * m_gmlScale);
         if (pw.hsp != prevHsp) ch.setXSpeed(Number(pw.hsp) * m_gmlScale);
         if (pw.vsp != prevVsp)
         {
            ch.setYSpeed(Number(pw.vsp) * m_gmlScale);
         }
         if (pw.djumps != prevDj)
         {
            if (int(pw.djumps) == 0) ch.resetJumps();
            else ch.setMidairJumpCount(int(pw.djumps));
         }
         if (int(pw._applyState || 0) == 10 || int(pw._applyState || 0) == 11)
         {
            var oh:Number = Number(pw.old_hsp || 0);
            var ov:Number = Number(pw.old_vsp || 0);
            var kbMag:Number = Math.sqrt(oh * oh + ov * ov);
            var kbAng:Number = kbMag > 0.05 ? ((Math.atan2(-ov, oh) * 180.0 / Math.PI + 360.0) % 360.0) : 90.0;
            var hitSt:int = int(Math.max(8, Number(pw.hitstun || 14)));
            var tookGml:Boolean = false;
            try
            {
               tookGml = ch.takeDamage({
                  player_id: -1,
                  team_id: -1,
                  damage: Math.max(0.5, Number(pw._pendingDmg || 0)),
                  direction: kbAng,
                  power: Math.min(180, Math.max(20, kbMag * 8)),
                  kbConstant: Math.min(140, Math.max(30, kbMag * 8)),
                  reversableAngle: false,
                  hasEffect: true,
                  effect_id: ""effect_hit2"",
                  effectSound: ""brawl_kick_m"",
                  hitStun: hitSt,
                  xloc: ch.getX(),
                  yloc: ch.getY() - 24
               }, null, new Rectangle(ch.getX() - 12, ch.getY() - 36, 24, 24));
            }
            catch (tgErr:*)
            {
               tookGml = false;
            }
            if (!tookGml)
            {
               if (kbMag > 0.05) ch.applyKnockback(kbMag, kbAng);
               ch.forceHitStun(hitSt);
            }
            pw._applyState = 0;
         }
      }

      private function execScript(ast:Array, selfObj:Object) : *
      {
         m_selfStack.push(selfObj);
         m_otherStack.push(selfObj);
         m_localStack.push({});
         var prevFlow:int = m_flow;
         var prevRet:* = m_retVal;
         m_flow = 0;
         m_retVal = null;
         execList(ast);
         var res:* = m_retVal;
         m_flow = prevFlow;
         m_retVal = prevRet;
         m_localStack.pop();
         m_otherStack.pop();
         m_selfStack.pop();
         return res;
      }

      private function curSelf() : Object { return m_selfStack[m_selfStack.length - 1]; }
      private function curOther() : Object { return m_otherStack[m_otherStack.length - 1]; }
      private function curLocals() : Object { return m_localStack[m_localStack.length - 1]; }

      private function execList(list:Array) : void
      {
         if (!list) return;
         var i:int = 0;
         for (i = 0; i < list.length; i++)
         {
            execStmt(list[i] as Array);
            if (m_flow != 0) return;
         }
      }

      private function execStmt(st:Array) : void
      {
         if (!st || st.length == 0 || m_flow != 0) return;
         var op:String = String(st[0]);
         var i:int = 0;
         if (op == ""blk"")
         {
            execList(st[1] as Array);
         }
         else if (op == ""var"")
         {
            var locs:Object = curLocals();
            for (i = 1; i < st.length; i++)
            {
               var decl:Array = st[i] as Array;
               var vn:String = String(decl[0]);
               locs[vn] = decl[1] !== null ? evalExpr(decl[1]) : 0;
            }
         }
         else if (op == ""expr"")
         {
            evalExpr(st[1]);
         }
         else if (op == ""set"")
         {
            assignLval(st[2], String(st[1]), evalExpr(st[3]));
         }
         else if (op == ""if"")
         {
            if (truthy(evalExpr(st[1])))
               execStmt(st[2] as Array);
            else if (st[3] !== null)
               execStmt(st[3] as Array);
         }
         else if (op == ""while"")
         {
            m_loopDepth++;
            var guardW:int = 0;
            while (truthy(evalExpr(st[1])) && guardW++ < 2000)
            {
               execStmt(st[2] as Array);
               if (m_flow == 1) { m_flow = 0; break; }
               if (m_flow == 2) { m_flow = 0; continue; }
               if (m_flow == 3) break;
            }
            m_loopDepth--;
         }
         else if (op == ""do_until"")
         {
            m_loopDepth++;
            var guardD:int = 0;
            do
            {
               execStmt(st[1] as Array);
               if (m_flow == 1) { m_flow = 0; break; }
               if (m_flow == 2) { m_flow = 0; }
               if (m_flow == 3) break;
            } while (!truthy(evalExpr(st[2])) && guardD++ < 2000);
            m_loopDepth--;
         }
         else if (op == ""repeat"")
         {
            var cnt:int = int(evalExpr(st[1]));
            if (cnt > 2000) cnt = 2000;
            m_loopDepth++;
            for (i = 0; i < cnt; i++)
            {
               execStmt(st[2] as Array);
               if (m_flow == 1) { m_flow = 0; break; }
               if (m_flow == 2) { m_flow = 0; continue; }
               if (m_flow == 3) break;
            }
            m_loopDepth--;
         }
         else if (op == ""for"")
         {
            if (st[1] !== null) execStmt(st[1] as Array);
            m_loopDepth++;
            var guardF:int = 0;
            while (truthy(evalExpr(st[2])) && guardF++ < 2000)
            {
               execStmt(st[4] as Array);
               if (m_flow == 1) { m_flow = 0; break; }
               if (m_flow == 2) { m_flow = 0; }
               if (m_flow == 3) break;
               if (st[3] !== null) execStmt(st[3] as Array);
            }
            m_loopDepth--;
         }
         else if (op == ""switch"")
         {
            var sv:* = evalExpr(st[1]);
            var cases:Array = st[2] as Array;
            var matched:Boolean = false;
            var defIdx:int = -1;
            m_loopDepth++;
            for (i = 0; i < cases.length; i++)
            {
               var cPair:Array = cases[i] as Array;
               if (cPair[0] === null) { defIdx = i; continue; }
               if (gmlEq(sv, evalExpr(cPair[0])))
               {
                  matched = true;
                  var j:int = i;
                  for (j = i; j < cases.length; j++)
                  {
                     execList((cases[j] as Array)[1] as Array);
                     if (m_flow == 1) { m_flow = 0; break; }
                     if (m_flow != 0) break;
                  }
                  break;
               }
            }
            if (!matched && defIdx >= 0)
            {
               execList((cases[defIdx] as Array)[1] as Array);
               if (m_flow == 1) m_flow = 0;
            }
            m_loopDepth--;
         }
         else if (op == ""with"")
         {
            execWith(st[1], st[2] as Array);
         }
         else if (op == ""break"") { m_flow = 1; }
         else if (op == ""continue"") { m_flow = 2; }
         else if (op == ""exit"") { m_flow = 3; }
         else if (op == ""ret"")
         {
            m_retVal = st[1] !== null ? evalExpr(st[1]) : null;
            m_flow = 3;
         }
      }

      private function execWith(targetExpr:*, body:Array) : void
      {
         var callerSelf:Object = curSelf();
         var targets:Array = [];
         var isPlayers:Boolean = false;

         if (targetExpr is Array && targetExpr[0] == ""id"")
         {
            var tid:String = String(targetExpr[1]);
            if (tid == ""oPlayer"" || tid == ""asset_get"" || tid == ""obj_player"" || tid == ""player"")
            {
               targets = m_isCrusade ? buildCrusadePlayers() : buildPlayersList();
               isPlayers = true;
            }
            else if (tid == ""obj_stage_main"")
            {
               targets = [m_main];
            }
            else if (m_isCrusade && (tid == ""obj_stage_bg"" || tid == ""obj_spark"" || tid == ""obj_stage_extra"" || tid == ""obj_projectile""))
            {
               for (var ci:int = 0; ci < m_crusadeInstances.length; ci++)
               {
                  var cinst:Object = m_crusadeInstances[ci];
                  if (cinst && !cinst.destroyed && String(cinst.objKind || """") == tid) targets.push(cinst);
               }
            }
            else if (tid == ""obj_stage_article"")
            {
               targets = m_articles.slice();
            }
            else if (tid == ""pHitBox"")
            {
               targets = m_hitboxes.slice();
            }
            else if (tid == ""hit_fx_obj"")
            {
               targets = m_hitfx.slice();
            }
            else
            {
               var tv:* = evalExpr(targetExpr);
               if (isStruct(tv)) targets = [tv];
            }
         }
         else if (targetExpr is Array && targetExpr[0] == ""call"" && targetExpr[1] == ""asset_get"")
         {
            var aname:String = String(evalExpr(targetExpr[2]));
            if (aname == ""oPlayer"")
            {
               targets = buildPlayersList();
               isPlayers = true;
            }
            else
            {
               var av:* = evalExpr(targetExpr);
               if (isStruct(av)) targets = [av];
            }
         }
         else
         {
            var val:* = evalExpr(targetExpr);
            if (val === -3)
            {
               targets = m_articles.slice();
            }
            else if (isStruct(val))
            {
               targets = [val];
            }
         }

         var i:int = 0;
         for (i = 0; i < targets.length; i++)
         {
            var t:Object = targets[i];
            if (!t || t.destroyed) continue;
            var tIsPlayer:Boolean = isPlayers || t.kind == ""player"";
            var px:Number = 0, py:Number = 0, ph:Number = 0, pv:Number = 0;
            var pf:Boolean = false;
            var pdj:int = 0;
            if (tIsPlayer)
            {
               px = t.x; py = t.y; ph = m_isCrusade ? Number(t.hspeed || 0) : Number(t.hsp || 0); pv = m_isCrusade ? Number(t.vspeed || 0) : Number(t.vsp || 0); pf = t.free; pdj = t.djumps;
            }
            m_selfStack.push(t);
            m_otherStack.push(callerSelf);
            execStmt(body);
            m_otherStack.pop();
            m_selfStack.pop();
            if (tIsPlayer)
            {
               if (m_isCrusade) syncCrusadePlayerBack(t, px, py, ph, pv);
               else syncPlayerBack(t, px, py, ph, pv, pf, pdj);
            }
            if (m_flow == 1) { m_flow = 0; break; }
            if (m_flow == 2) { m_flow = 0; continue; }
            if (m_flow == 3) break;
         }
      }

      private function evalExpr(e:*) : *
      {
         if (e === null || e is Number || e is String || e is Boolean)
            return e;
         var arr:Array = e as Array;
         if (!arr) return e;
         var op:String = String(arr[0]);

         if (op == ""id"") return resolveIdent(String(arr[1]));
         if (op == ""dot"") return resolveDot(evalExpr(arr[1]), String(arr[2]));
         if (op == ""idx"")
         {
            var cont:* = evalExpr(arr[1]);
            var key:* = evalExpr(arr[2]);
            return isStruct(cont) ? cont[key] : 0;
         }
         if (op == ""arr"")
         {
            var resA:Array = [];
            var i:int = 1;
            for (i = 1; i < arr.length; i++) resA.push(evalExpr(arr[i]));
            return resA;
         }
         if (op == ""obj"")
         {
            var resO:Object = {};
            var k:int = 1;
            for (k = 1; k + 1 < arr.length; k += 2) resO[String(arr[k])] = evalExpr(arr[k + 1]);
            return resO;
         }
         if (op == ""un"")
         {
            var uo:String = String(arr[1]);
            var uv:* = evalExpr(arr[2]);
            if (uo == ""!"") return truthy(uv) ? 0 : 1;
            if (uo == ""-"") return -Number(uv);
            if (uo == ""~"") return ~int(uv);
            return uv;
         }
         if (op == ""pre"" || op == ""post"")
         {
            var delta:Number = String(arr[1]) == ""++"" ? 1 : -1;
            var oldV:Number = Number(evalExpr(arr[2]));
            var newV:Number = oldV + delta;
            assignLval(arr[2], ""="", newV);
            return op == ""pre"" ? newV : oldV;
         }
         if (op == ""tern"")
         {
            return truthy(evalExpr(arr[1])) ? evalExpr(arr[2]) : evalExpr(arr[3]);
         }
         if (op == ""bin"")
         {
            var bo:String = String(arr[1]);
            if (bo == ""&&"") return (truthy(evalExpr(arr[2])) && truthy(evalExpr(arr[3]))) ? 1 : 0;
            if (bo == ""||"") return (truthy(evalExpr(arr[2])) || truthy(evalExpr(arr[3]))) ? 1 : 0;
            var L:* = evalExpr(arr[2]);
            var R:* = evalExpr(arr[3]);
            switch (bo)
            {
               case ""+"": return (L is String || R is String) ? (String(L) + String(R)) : (Number(L) + Number(R));
               case ""-"": return Number(L) - Number(R);
               case ""*"": return Number(L) * Number(R);
               case ""/"": return Number(R) != 0 ? (Number(L) / Number(R)) : 0;
               case ""%"": return Number(R) != 0 ? (Number(L) % Number(R)) : 0;
               case ""div"": return Number(R) != 0 ? int(Number(L) / Number(R)) : 0;
               case ""=="": return gmlEq(L, R) ? 1 : 0;
               case ""!="": return gmlEq(L, R) ? 0 : 1;
               case ""<"": return Number(L) < Number(R) ? 1 : 0;
               case ""<="": return Number(L) <= Number(R) ? 1 : 0;
               case "">"": return Number(L) > Number(R) ? 1 : 0;
               case "">="": return Number(L) >= Number(R) ? 1 : 0;
               case ""&"": return int(L) & int(R);
               case ""|"": return int(L) | int(R);
               case ""^"": return int(L) ^ int(R);
               case ""<<"": return int(L) << int(R);
               case "">>"": return int(L) >> int(R);
               case ""in"": return (R is Object && (String(L) in R)) ? 1 : 0;
               case ""not_in"": return (R is Object && (String(L) in R)) ? 0 : 1;
            }
         }
         if (op == ""call"")
         {
            var args:Array = [];
            var ai:int = 2;
            for (ai = 2; ai < arr.length; ai++) args.push(evalExpr(arr[ai]));
            return callFunc(String(arr[1]), args);
         }
         return 0;
      }

      private function resolveIdent(name:String) : *
      {
         if (name == ""self"") return curSelf();
         if (name == ""other"") return curOther();
         if (m_isCrusade)
         {
            if (name == ""global"") return m_global;
            if (name == ""timer_speed"") return 1;
            if (name == ""obj_stage_bg"") return m_main;
            if (name == ""obj_game_control"") return m_gameControl;
            if (name == ""player"") return ""__CRUSADE_PLAYER__"";
            if (name == ""char_stage0"") return ""crusade_user0"";
            if (name == ""char_stage1"") return ""crusade_user1"";
            if (name == ""char_stage2"") return ""crusade_user2"";
            if (name == ""char_stage3"") return ""crusade_user3"";
            if (name == ""no_script"") return """";
            if (name.indexOf(""obj_"") == 0) return name;
         }
         if (name == ""obj_stage_main"") return m_main;
         if (name == ""obj_stage_article"") return -10;
         if (name == ""pHitBox"") return -11;
         if (name == ""hit_fx_obj"") return -12;
         if (name == ""oPlayer"") return -13;
         if (name == ""room_width"") return m_roomW;
         if (name == ""room_height"") return m_gmlRoomH;
         if (name == ""current_second"") return int(new Date().seconds);
         if (name == ""current_minute"") return int(new Date().minutes);

         var locs:Object = curLocals();
         if (name in locs) return locs[name];
         var s:Object = curSelf();
         if (s)
         {
            if (name == ""image_number"") return (s.sprite_index && s.sprite_index.total) ? int(s.sprite_index.total) : 1;
            if (name == ""bbox_left"") return getBbox(s, 0);
            if (name == ""bbox_right"") return getBbox(s, 1);
            if (name == ""bbox_top"") return getBbox(s, 2);
            if (name == ""bbox_bottom"") return getBbox(s, 3);
            if (name in s) return s[name];
         }
         if (m_main && (name in m_main)) return m_main[name];
         return 0;
      }

      private function resolveDot(obj:*, prop:String) : *
      {
         if (!isStruct(obj)) return 0;
         if (prop == ""image_number"") return (obj.sprite_index && obj.sprite_index.total) ? int(obj.sprite_index.total) : 1;
         if (prop == ""bbox_left"") return getBbox(obj, 0);
         if (prop == ""bbox_right"") return getBbox(obj, 1);
         if (prop == ""bbox_top"") return getBbox(obj, 2);
         if (prop == ""bbox_bottom"") return getBbox(obj, 3);
         if (prop in obj) return obj[prop];
         return 0;
      }

      private function getBbox(obj:Object, side:int) : Number
      {
         if (!obj) return 0;
         var ox0:Number = Number(obj.x || 0);
         var oy0:Number = Number(obj.y || 0);
         if (obj.kind == ""player"")
         {
            if (side == 0) return ox0 - 18;
            if (side == 1) return ox0 + 18;
            if (side == 2) return oy0 - Number(obj.char_height || 54);
            return oy0;
         }
         var mSpr:Object = isStruct(obj.mask_index) ? obj.mask_index : (isStruct(obj.sprite_index) ? obj.sprite_index : null);
         if (!mSpr)
         {
            if (side == 0) return ox0 - 16;
            if (side == 1) return ox0 + 16;
            if (side == 2) return oy0 - 16;
            return oy0 + 16;
         }
         var ts:Number = Math.max(1, Number(mSpr.texScale || 1));
         var fw:Number = Number(mSpr.fw || 0) / ts;
         var fh:Number = Number(mSpr.fh || 0) / ts;
         var spOx:Number = Number(mSpr.ox || 0);
         var spOy:Number = Number(mSpr.oy || 0);
         var sx:Number = Number(obj.image_xscale !== undefined ? obj.image_xscale : 1);
         var sy:Number = Number(obj.image_yscale !== undefined ? obj.image_yscale : 1);
         var x1:Number = ox0 - spOx * sx;
         var x2:Number = x1 + fw * sx;
         var y1:Number = oy0 - spOy * sy;
         var y2:Number = y1 + fh * sy;
         if (side == 0) return Math.min(x1, x2);
         if (side == 1) return Math.max(x1, x2) - 1;
         if (side == 2) return Math.min(y1, y2);
         return Math.max(y1, y2) - 1;
      }

      private function hitsTerrainAt(gx:Number, gy:Number, includePlatforms:Boolean, solidMask:Object, platMasks:Array) : Boolean
      {
         var psx:Number = (gx - m_roomW * 0.5) * m_gmlScale;
         var psy:Number = (gy - m_roomH * 0.5) * m_gmlScale;
         if (solidMask && StagePackRuntime.hitMaskSolid(solidMask, psx, psy)) return true;
         if (includePlatforms && platMasks)
         {
            var pmi:int = 0;
            for (pmi = 0; pmi < platMasks.length; pmi++)
            {
               if (StagePackRuntime.hitMaskSolid(platMasks[pmi], psx, psy)) return true;
            }
         }
         return false;
      }

      private function assignLval(lval:*, op:String, rhs:*) : void
      {
         var arr:Array = lval as Array;
         if (!arr) return;
         var kind:String = String(arr[0]);
         if (kind == ""id"")
         {
            var nm:String = String(arr[1]);
            var locs:Object = curLocals();
            var target:Object = (nm in locs) ? locs : curSelf();
            target[nm] = applyAssignOp(target[nm], op, rhs);
         }
         else if (kind == ""dot"")
         {
            var obj:* = evalExpr(arr[1]);
            var prop:String = String(arr[2]);
            if (isStruct(obj))
            {
               obj[prop] = applyAssignOp(obj[prop], op, rhs);
               if (m_isCrusade && obj.kind == ""player"" && obj._ch)
               {
                  try
                  {
                     if (prop == ""x"")
                     {
                        var dnx:Number = (Number(obj.x) - m_crusadeCenterX) * m_gmlScale;
                        if (""setX"" in obj._ch) obj._ch.setX(dnx);
                        else { var dmcx:* = obj._ch.getMC(); if (dmcx) dmcx.x = dnx; }
                     }
                     else if (prop == ""y"")
                     {
                        var dny:Number = (Number(obj.y) - m_crusadeCenterY) * m_gmlScale;
                        if (""setY"" in obj._ch) obj._ch.setY(dny);
                        else { var dmcy:* = obj._ch.getMC(); if (dmcy) dmcy.y = dny; }
                     }
                     else if (prop == ""hspeed"" && (""setXSpeed"" in obj._ch)) obj._ch.setXSpeed(Number(obj.hspeed) * m_gmlScale);
                     else if (prop == ""vspeed"" && (""setYSpeed"" in obj._ch)) obj._ch.setYSpeed(Number(obj.vspeed) * m_gmlScale);
                  }
                  catch (dperr:*) {}
               }
            }
         }
         else if (kind == ""idx"")
         {
            var cont:* = evalExpr(arr[1]);
            var k:* = evalExpr(arr[2]);
            if (!isStruct(cont) && arr[1] is Array)
            {
               var lhsArr:Array = arr[1] as Array;
               if (lhsArr[0] == ""id"")
               {
                  var anm:String = String(lhsArr[1]);
                  var alocs:Object = curLocals();
                  var atgt:Object = (anm in alocs) ? alocs : curSelf();
                  if (atgt) { atgt[anm] = []; cont = atgt[anm]; }
               }
               else if (lhsArr[0] == ""dot"")
               {
                  var adObj:* = evalExpr(lhsArr[1]);
                  if (isStruct(adObj)) { adObj[String(lhsArr[2])] = []; cont = adObj[String(lhsArr[2])]; }
               }
            }
            if (isStruct(cont))
            {
               var nextVal:* = applyAssignOp(cont[k], op, rhs);
               cont[k] = nextVal;
               if (m_isCrusade && arr[1] is Array && String((arr[1] as Array)[1] || """") == ""background_visible"")
               {
                  syncCrusadeCameraBgVisible(int(k), truthy(nextVal));
               }
            }
         }
      }

      private static function isStruct(v:*) : Boolean
      {
         return v !== null && v !== undefined && !(v is Number) && !(v is String) && !(v is Boolean);
      }

      private function applyAssignOp(cur:*, op:String, rhs:*) : *
      {
         if (op == ""="") return rhs;
         if (op == ""+="") return (cur is String || rhs is String) ? (String(cur) + String(rhs)) : (Number(cur || 0) + Number(rhs));
         if (op == ""-="") return Number(cur || 0) - Number(rhs);
         if (op == ""*="") return Number(cur || 0) * Number(rhs);
         if (op == ""/="") return Number(rhs) != 0 ? (Number(cur || 0) / Number(rhs)) : 0;
         if (op == ""%="") return Number(rhs) != 0 ? (Number(cur || 0) % Number(rhs)) : 0;
         if (op == ""&="") return int(cur || 0) & int(rhs);
         if (op == ""|="") return int(cur || 0) | int(rhs);
         if (op == ""^="") return int(cur || 0) ^ int(rhs);
         return rhs;
      }

      private static function truthy(v:*) : Boolean
      {
         if (v === null || v === undefined || v === false) return false;
         if (v is Number || v is int || v is uint) return Number(v) >= 0.5 || Number(v) <= -0.5;
         if (v is String) return String(v).length > 0;
         return true;
      }

      private static function gmlEq(a:*, b:*) : Boolean
      {
         if (a === b) return true;
         if ((a === null || a === undefined) && (b === null || b === undefined)) return true;
         if (isStruct(a) || isStruct(b)) return false;
         if ((a is Number || a is Boolean) && (b is Number || b is Boolean)) return Number(a) == Number(b);
         return String(a) == String(b);
      }

      private static function compactDeadHitboxes(arr:Array) : void
      {
         var i:int = arr.length - 1;
         while (i >= 0)
         {
            if (!arr[i] || arr[i].deadAck) arr.splice(i, 1);
            i--;
         }
      }

      private static function compactDestroyed(arr:Array) : void
      {
         var i:int = arr.length - 1;
         while (i >= 0)
         {
            if (!arr[i] || arr[i].destroyed)
            {
               if (arr[i] && arr[i].dynPlat)
               {
                  try
                  {
                     arr[i].dynPlat.setY(30000);
                     var cmc:* = arr[i].dynPlat.getMC();
                     if (cmc)
                     {
                        if (cmc.ledgeL) cmc.ledgeL.y = 30000;
                        if (cmc.ledgeR) cmc.ledgeR.y = 30000;
                     }
                  }
                  catch (e:*) {}
                  if (arr[i].dynPlatSlot) { arr[i].dynPlatSlot.inUse = false; arr[i].dynPlatSlot = null; }
                  arr[i].dynPlat = null;
               }
               arr.splice(i, 1);
            }
            i--;
         }
      }

      private function callFunc(fn:String, args:Array) : *
      {
         if (fn in m_funcs)
         {
            var fDef:Object = m_funcs[fn];
            var fLoc:Object = {};
            var ps:Array = fDef.params as Array;
            var pi:int = 0;
            for (pi = 0; pi < ps.length; pi++)
               fLoc[String(ps[pi])] = pi < args.length ? args[pi] : 0;
            fLoc[""argument""] = args ? args.concat() : [];
            fLoc[""argument_count""] = args ? args.length : 0;
            for (pi = 0; pi < args.length && pi < 16; pi++)
               fLoc[""argument"" + pi] = args[pi];
            m_localStack.push(fLoc);
            var pf:int = m_flow;
            var pr:* = m_retVal;
            m_flow = 0;
            m_retVal = null;
            execList(fDef.body as Array);
            var out:* = m_retVal;
            m_flow = pf;
            m_retVal = pr;
            m_localStack.pop();
            return out;
         }

         switch (fn)
         {
            case ""sprite_get"":
            {
               var sk:String = String(args[0] || """").toLowerCase();
               return m_sprites[sk] || null;
            }
            case ""asset_get"":
            {
               var ak:String = String(args[0] || """").toLowerCase();
               if (ak == ""oplayer"") return -13;
               if (ak == ""empty_sprite"") return null;
               return ak;
            }
            case ""sprite_change_offset"":
            {
               var spMeta:Object = m_sprites[String(args[0] || """").toLowerCase()];
               if (spMeta) { spMeta.ox = Number(args[1] || 0); spMeta.oy = Number(args[2] || 0); }
               return 0;
            }
            case ""sprite_get_width"": return (args[0] && args[0].fw) ? (Number(args[0].fw) / Math.max(1, Number(args[0].texScale || 1))) : 32;
            case ""sprite_get_height"": return (args[0] && args[0].fh) ? (Number(args[0].fh) / Math.max(1, Number(args[0].texScale || 1))) : 32;
            case ""sound_get"": return String(args[0] || """");
            case ""sound_play"":
            {
               if (m_isCrusade)
               {
                  var spName:String = m_crusadeSounds[String(int(args[0]))];
                  if (spName) { try { SSF2API.playSound(spName); } catch (sperr:*) {} }
                  else if (args[0] is String && String(args[0]).length > 0)
                  {
                     var sps:int = StagePackRuntime.playSfx(String(args[0]));
                     if (sps < 0) { try { SSF2API.playSound(String(args[0])); } catch (sperr2:*) {} }
                  }
                  return 0;
               }
               return StagePackRuntime.playSfx(String(args[0] || """"), args.length > 1 && Number(args[1]) > 0, args.length > 3 ? Number(args[3]) : 1.0);
            }
            case ""sound_stop"": StagePackRuntime.stopSfx(args[0]); return 0;
            case ""is_aether_stage"": return m_useAether ? 1 : 0;
            case ""get_gameplay_time"": return m_ticks60;
            case ""get_game_timer"": return m_isCountdownTimer ? (m_prevRawTimer * 2) : 0;
            case ""get_stage_data"":
            {
               var sdKey:int = int(args[0]);
               if (sdKey == 0) return m_roomW * 0.5;
               if (sdKey == 1) return m_roomH * 0.5;
               if (sdKey == 2) return 240;
               if (sdKey == 3) return 240;
               if (sdKey == 4) return 300;
               return 0;
            }
            case ""get_marker_x"":
            {
               var mkx:Object = m_markers[String(int(args[0]))];
               return mkx ? Number(mkx.x) : m_roomW * 0.5;
            }
            case ""get_marker_y"":
            {
               var mky:Object = m_markers[String(int(args[0]))];
               return mky ? Number(mky.y) : m_roomH * 0.5;
            }
            case ""set_bg_data"": return setBgData(int(args[0]), int(args[1]), Number(args[2]));
            case ""get_bg_data"": return getBgData(int(args[0]), int(args[1]));
            case ""view_get_xview"": return (m_camX - Number(m_cfg.camera.width || 840) * 0.5) / m_gmlScale + m_roomW * 0.5;
            case ""view_get_yview"": return (m_camY - Number(m_cfg.camera.height || 472.5) * 0.5) / m_gmlScale + m_roomH * 0.5;
            case ""view_get_wview"": return Number(m_cfg.camera.width || 840) / m_gmlScale;
            case ""view_get_hview"": return Number(m_cfg.camera.height || 472.5) / m_gmlScale;
            case ""shake_camera"":
            {
               var cam:* = SSF2API.getCamera();
               if (cam) cam.shake(int(args[0] || 4));
               return 0;
            }
            case ""get_match_setting"":
            {
               var msKey:int = int(args[0]);
               if (msKey == 1) return 1.0;
               if (msKey == 2) return 0;
               if (msKey == 3) return 1;
               return 0;
            }
            case ""get_char_info"": return """";
            case ""get_player_damage"":
            {
               var cs:Array = SSF2API.getCharacters();
               var idxP:int = int(args[0]) - 1;
               return (idxP >= 0 && idxP < cs.length && cs[idxP]) ? Number(cs[idxP].getDamage()) : 0;
            }
            case ""is_laststock"":
            {
               var lcs:Array = SSF2API.getCharacters();
               var lci:int = 0;
               for (lci = 0; lci < lcs.length; lci++)
               {
                  if (lcs[lci] && int(lcs[lci].getLives()) == 1) return 1;
               }
               return 0;
            }
            case ""instance_create"":
            {
               if (m_isCrusade)
               {
                  var icKind:String = String(args[2] || ""obj_spark"");
                  var icInst:Object = {
                     _uid: m_nextId++,
                     objKind: icKind,
                     x: Number(args[0] || 0),
                     y: Number(args[1] || 0),
                     xstart: Number(args[0] || 0),
                     ystart: Number(args[1] || 0),
                     hspeed: 0,
                     vspeed: 0,
                     image_index: 0,
                     image_speed: 0,
                     image_xscale: 1,
                     image_yscale: 1,
                     image_angle: 0,
                     image_alpha: 1,
                     depth: -5,
                     visible: 1,
                     loop: 0,
                     destroyed: false
                  };
                  icInst.id = icInst;
                  m_crusadeInstances.push(icInst);
                  return icInst;
               }
               var objKind:String = String(args[2] || """");
               var numA:int = args.length > 3 ? int(args[3]) : 1;
               if (objKind == ""obj_stage_article"" || objKind == ""obj_stage_article_platform"" || objKind == ""obj_stage_article_solid"")
               {
                  var na:Object = makeArticle(numA, Number(args[0] || 0), Number(args[1] || 0));
                  if (objKind == ""obj_stage_article_platform"") na.objType = 1;
                  else if (objKind == ""obj_stage_article_solid"") na.objType = 2;
                  var iAst:Array = m_scripts[""article_"" + numA + ""_init""] as Array;
                  if (iAst) execScript(iAst, na);
                  syncArticlePlatform(na);
                  return na;
               }
               return null;
            }
            case ""instance_destroy"":
            {
               if (m_isCrusade)
               {
                  var idSelf:Object = curSelf();
                  if (idSelf && idSelf != m_main) idSelf.destroyed = true;
                  return 0;
               }
               var dt:* = args.length > 0 ? args[0] : curSelf();
               if (isStruct(dt))
               {
                  dt.destroyed = true;
                  releaseArticlePlatform(dt);
               }
               return 0;
            }
            case ""instance_exists"":
            {
               var ie:* = args[0];
               if (m_isCrusade)
               {
                  if (!ie || ie === -4 || ie === 0) return 0;
                  if (isStruct(ie)) return ie.destroyed ? 0 : 1;
                  if (String(ie) == ""__CRUSADE_PLAYER__"") return buildCrusadePlayers().length > 0 ? 1 : 0;
                  for (var iei:int = 0; iei < m_crusadeInstances.length; iei++)
                  {
                     var ieo:Object = m_crusadeInstances[iei];
                     if (ieo && !ieo.destroyed && String(ieo.objKind || """") == String(ie)) return 1;
                  }
                  return 0;
               }
               if (ie === null || ie === -4 || ie === 0) return 0;
               if (ie === -11) return m_hitboxes.length > 0 ? 1 : 0;
               if (ie === -12) return m_hitfx.length > 0 ? 1 : 0;
               if (isStruct(ie)) return ie.destroyed ? 0 : 1;
               return 0;
            }
            case ""variable_instance_exists"": return (isStruct(args[0]) && (String(args[1]) in args[0])) ? 1 : 0;
            case ""variable_instance_set"": if (isStruct(args[0])) args[0][String(args[1])] = args[2]; return 0;
            case ""variable_instance_get"": return (isStruct(args[0]) && (String(args[1]) in args[0])) ? args[0][String(args[1])] : 0;
            case ""sprite_get_xoffset"": return (args[0] && args[0].ox !== undefined) ? Number(args[0].ox) : 0;
            case ""sprite_get_yoffset"": return (args[0] && args[0].oy !== undefined) ? Number(args[0].oy) : 0;
            case ""get_instance_x"": return isStruct(args[0]) ? Number(args[0].x || 0) : 0;
            case ""get_instance_y"": return isStruct(args[0]) ? Number(args[0].y || 0) : 0;
            case ""get_instance_player"": return isStruct(args[0]) ? int(args[0].player || 0) : 0;
            case ""point_in_rectangle"":
            {
               var rx0:Number = Number(args[0]);
               var ry0:Number = Number(args[1]);
               return (rx0 >= Number(args[2]) && rx0 <= Number(args[4]) && ry0 >= Number(args[3]) && ry0 <= Number(args[5])) ? 1 : 0;
            }
            case ""angle_difference"":
            {
               var ad:Number = ((Number(args[0]) - Number(args[1])) % 360.0 + 540.0) % 360.0 - 180.0;
               return ad;
            }
            case ""degtorad"": return Number(args[0]) * Math.PI / 180.0;
            case ""radtodeg"": return Number(args[0]) * 180.0 / Math.PI;
            case ""position_meeting"": return checkPointMeeting(Number(args[0]), Number(args[1]), args[2]) ? 1 : 0;
            case ""place_meeting"": return checkObjMeeting(curSelf(), Number(args[0]), Number(args[1]), args[2]) ? 1 : 0;
            case ""instance_place"": return findInstancePlace(curSelf(), Number(args[0]), Number(args[1]), args[2]);
            case ""instance_nearest"": return findNearestPlayer(Number(args[0]), Number(args[1]));
            case ""set_num_hitboxes"": return 0;
            case ""set_hitbox_value"": return setHitboxVal(int(args[0]), int(args[1]), int(args[2]), args[3]);
            case ""reset_hitbox_value"":
            {
               if (m_hitboxTemplates[int(args[0])] && m_hitboxTemplates[int(args[0])][int(args[1])])
                  delete m_hitboxTemplates[int(args[0])][int(args[1])][int(args[2])];
               return 0;
            }
            case ""user_event"":
            {
               var ueAst:Array = m_scripts[""user_event"" + int(args[0])] as Array;
               if (ueAst) execScript(ueAst, curSelf());
               return 0;
            }
            case ""has_rune"":
            case ""gpu_set_blendmode"":
            case ""shader_end"":
            case ""print_debug"":
            case ""draw_debug_text"":
               return 0;
            case ""create_hitbox"": return spawnHitbox(int(args[0]), int(args[1]), Number(args[2]), Number(args[3]));
            case ""destroy_hitboxes"":
            {
               var dhSelf:Object = curSelf();
               var dhi:int = 0;
               for (dhi = 0; dhi < m_hitboxes.length; dhi++)
               {
                  var dhb:Object = m_hitboxes[dhi];
                  if (dhb && (dhb.owner === dhSelf || dhb.player === dhSelf.player)) dhb.destroyed = true;
               }
               return 0;
            }
            case ""set_player_damage"":
            {
               var spdChars:Array = SSF2API.getCharacters();
               var spdIdx:int = int(args[0]) - 1;
               if (spdIdx >= 0 && spdIdx < spdChars.length && spdChars[spdIdx])
               {
                  try { spdChars[spdIdx].setDamage(Number(args[1] || 0)); } catch (spde:*) {}
               }
               return 0;
            }
            case ""get_kb_formula"": return Number(args[3] || 4) + Number(args[0] || 0) * 0.08 * Number(args[5] || 0.2);
            case ""get_hitstop_formula"": return Math.max(1, Number(args[2] || 4) + Number(args[4] || 0));
            case ""get_hitbox_angle"": return args[0] ? Number(args[0].angle || 45) : 45;
            case ""set_state"":
            {
               var stSelf:Object = curSelf();
               if (stSelf && stSelf.kind == ""player"") stSelf._applyState = int(args[0]);
               return 0;
            }
            case ""hit_fx_create"": return { sprite: args[0], length: int(args[1] || 18) };
            case ""spawn_hit_fx"":
            {
               var fxd:* = args[2];
               if (!isStruct(fxd) || !isStruct(fxd.sprite)) return { destroyed: true };
               var fxo:Object = { _uid: m_nextId++, kind: ""fx"", x: Number(args[0]), y: Number(args[1]), hsp: 0, vsp: 0, spr_dir: 1, sprite_index: fxd.sprite, hit_fx: fxd, player: 5, timer: 0, length: int(fxd.length || 18), depth: 0, destroyed: false };
               fxo.id = fxo;
               m_hitfx.push(fxo);
               return fxo;
            }
            case ""draw_sprite"":
            {
               drawSpriteExt(args[0], Number(args[1] || 0), Number(args[2] || 0), Number(args[3] || 0), 1, 1, 0, 0xFFFFFF, m_drawAlpha);
               return 0;
            }
            case ""draw_sprite_ext"":
            {
               drawSpriteExt(args[0], Number(args[1] || 0), Number(args[2] || 0), Number(args[3] || 0), Number(args[4] || 1), Number(args[5] || 1), Number(args[6] || 0), uint(args[7] || 0xFFFFFF), Number(args[8] !== undefined ? args[8] : 1) * m_drawAlpha);
               return 0;
            }
            case ""draw_sprite_tiled_ext"":
            {
               drawSpriteTiledExt(args[0], Number(args[1] || 0), Number(args[2] || 0), Number(args[3] || 0), Number(args[4] || 1), Number(args[5] || 1), Number(args[7] !== undefined ? args[7] : 1) * m_drawAlpha);
               return 0;
            }
            case ""draw_set_alpha"": m_drawAlpha = Number(args[0]); return 0;
            case ""draw_get_alpha"": return m_drawAlpha;
            case ""gpu_set_fog"": m_fogEnabled = truthy(args[0]); m_fogColor = uint(args[1] || 0xFFFFFF); return 0;
            case ""make_color_rgb"":
            case ""make_colour_rgb"": return ((int(args[0]) & 0xFF) << 16) | ((int(args[1]) & 0xFF) << 8) | (int(args[2]) & 0xFF);
            case ""color_get_red"": return (uint(args[0]) >> 16) & 0xFF;
            case ""color_get_green"": return (uint(args[0]) >> 8) & 0xFF;
            case ""color_get_blue"": return uint(args[0]) & 0xFF;
            case ""make_color_hsv"":
            {
               var hh:Number = (Number(args[0]) % 256) / 256.0 * 6.0;
               var ss:Number = Math.max(0, Math.min(1, Number(args[1]) / 255.0));
               var vv:Number = Math.max(0, Math.min(1, Number(args[2]) / 255.0));
               var c:Number = vv * ss;
               var x:Number = c * (1 - Math.abs((hh % 2) - 1));
               var m:Number = vv - c;
               var rr:Number = 0, gg:Number = 0, bb:Number = 0;
               if (hh < 1) { rr = c; gg = x; }
               else if (hh < 2) { rr = x; gg = c; }
               else if (hh < 3) { gg = c; bb = x; }
               else if (hh < 4) { gg = x; bb = c; }
               else if (hh < 5) { rr = x; bb = c; }
               else { rr = c; bb = x; }
               return (int((rr + m) * 255) << 16) | (int((gg + m) * 255) << 8) | int((bb + m) * 255);
            }
            case ""draw_rectangle_color"":
            case ""draw_rectangle_colour"":
            case ""draw_circle_colour"":
            case ""draw_circle_color"":
               return 0;
            case ""random_func"":
            case ""random_func_2"":
            {
               var rng:Number = Math.random() * Number(args[1] || 1);
               return truthy(args[2]) ? int(Math.floor(rng)) : rng;
            }
            case ""lerp"": return Number(args[0]) + (Number(args[1]) - Number(args[0])) * Number(args[2]);
            case ""clamp"":
            {
               var cv:Number = Number(args[0]);
               var cmin:Number = Number(args[1]);
               var cmax:Number = Number(args[2]);
               return cv < cmin ? cmin : (cv > cmax ? cmax : cv);
            }
            case ""abs"": return Math.abs(Number(args[0]));
            case ""round"": return Math.round(Number(args[0]));
            case ""floor"": return Math.floor(Number(args[0]));
            case ""ceil"": return Math.ceil(Number(args[0]));
            case ""sign"": var sv2:Number = Number(args[0]); return sv2 > 0 ? 1 : (sv2 < 0 ? -1 : 0);
            case ""min"": return Math.min(Number(args[0]), Number(args[1]));
            case ""max"": return Math.max(Number(args[0]), Number(args[1]));
            case ""sin"": return Math.sin(Number(args[0]));
            case ""cos"": return Math.cos(Number(args[0]));
            case ""dsin"": return Math.sin(Number(args[0]) * Math.PI / 180.0);
            case ""dcos"": return Math.cos(Number(args[0]) * Math.PI / 180.0);
            case ""sqrt"": return Math.sqrt(Math.max(0, Number(args[0])));
            case ""power"": return Math.pow(Number(args[0]), Number(args[1]));
            case ""point_distance"": return Math.sqrt(Math.pow(Number(args[2]) - Number(args[0]), 2) + Math.pow(Number(args[3]) - Number(args[1]), 2));
            case ""point_direction"": return (Math.atan2(-(Number(args[3]) - Number(args[1])), Number(args[2]) - Number(args[0])) * 180.0 / Math.PI + 360.0) % 360.0;
            case ""lengthdir_x"": return Number(args[0]) * Math.cos(Number(args[1]) * Math.PI / 180.0);
            case ""lengthdir_y"": return -Number(args[0]) * Math.sin(Number(args[1]) * Math.PI / 180.0);
            case ""ease_linear"": return evalEase(0, args);
            case ""ease_sineInOut"": return evalEase(1, args);
            case ""ease_sineOut"": return evalEase(2, args);
            case ""ease_circOut"": return evalEase(3, args);
            case ""ease_quartOut"": return evalEase(4, args);
            case ""ease_quartIn"": return evalEase(5, args);
            case ""ease_quartInOut"": return evalEase(6, args);
            case ""ease_expoOut"": return evalEase(7, args);
            case ""ease_backIn"": return evalEase(8, args);
            case ""ease_backOut"": return evalEase(9, args);
            case ""ease_backInOut"": return evalEase(10, args);
            case ""array_create"":
            {
               var ac:Array = [];
               var acLen:int = Math.max(0, Math.min(2048, int(args[0])));
               var acVal:* = args.length > 1 ? args[1] : 0;
               var aci:int = 0;
               for (aci = 0; aci < acLen; aci++) ac.push(acVal);
               return ac;
            }
            case ""is_array"": return (args[0] is Array) ? 1 : 0;
            case ""is_string"": return (args[0] is String) ? 1 : 0;
            case ""is_number"": return (args[0] is Number || args[0] is int || args[0] is uint) ? 1 : 0;
            case ""real"": return Number(args[0] || 0);
            case ""array_length"":
            case ""array_length_1d"": return (args[0] is Array) ? (args[0] as Array).length : 0;
            case ""array_push"": if (args[0] is Array) (args[0] as Array).push(args[1]); return 0;
            case ""array_find_index"": return (args[0] is Array) ? (args[0] as Array).indexOf(args[1]) : -1;
            case ""string"": return String(args[0]);
            case ""string_lower"": return String(args[0]).toLowerCase();
            case ""string_upper"": return String(args[0]).toUpperCase();
            case ""string_length"": return String(args[0]).length;
            case ""string_char_at"":
            {
               var scStr:String = String(args[0]);
               var scIdx:int = int(args[1]) - 1;
               return (scIdx >= 0 && scIdx < scStr.length) ? scStr.charAt(scIdx) : """";
            }
            case ""string_delete"":
            {
               var sdStr:String = String(args[0]);
               var sdStart:int = Math.max(0, int(args[1]) - 1);
               var sdCnt:int = Math.max(0, int(args[2]));
               return sdStr.substring(0, sdStart) + sdStr.substring(Math.min(sdStr.length, sdStart + sdCnt));
            }
            case ""string_count"":
            {
               var subS:String = String(args[0]);
               var hayS:String = String(args[1]);
               return (subS.length > 0 && hayS.indexOf(subS) >= 0) ? 1 : 0;
            }
            case ""is_real"": return (args[0] is Number || args[0] is int) ? 1 : 0;
            case ""create_projectile"":
            {
               if (!m_isCrusade) return 0;
               var csObj:Object = curSelf();
               var cpInst:Object = {
                  _uid: m_nextId++,
                  objKind: ""obj_projectile"",
                  damage: Number(args[0] || 0),
                  angle: Number(args[1] || 45),
                  bkb: Number(args[2] || 5),
                  kbg: Number(args[3] || 2),
                  hitstun: Number(args[4] || 10),
                  hitW: Number(args[8] || 1) * 32,
                  hitH: Number(args[9] || 1) * 32,
                  x: (csObj ? Number(csObj.x || 0) : 0) + Number(args[10] || 0),
                  y: (csObj ? Number(csObj.y || 0) : 0) + Number(args[11] || 0),
                  timer: 0,
                  time: Math.max(1, int(args[13] || 120)),
                  script: String(args[14] || """"),
                  hspeed: 0,
                  vspeed: 0,
                  image_index: 0,
                  image_speed: 0,
                  image_xscale: 1,
                  image_yscale: 1,
                  image_angle: 0,
                  image_alpha: 1,
                  depth: -5,
                  visible: 1,
                  destroyed: false
               };
               cpInst.id = cpInst;
               m_crusadeInstances.push(cpInst);
               m_main.proj = cpInst;
               return cpInst;
            }
            case ""instance_number"":
            {
               if (String(args[0]) == ""__CRUSADE_PLAYER__"") return buildCrusadePlayers().length;
               var inCnt:int = 0;
               for (var ini:int = 0; ini < m_crusadeInstances.length; ini++)
               {
                  if (m_crusadeInstances[ini] && !m_crusadeInstances[ini].destroyed && String(m_crusadeInstances[ini].objKind || """") == String(args[0])) inCnt++;
               }
               return inCnt;
            }
            case ""instance_find"":
            {
               var ifIdx:int = int(args[1]);
               if (String(args[0]) == ""__CRUSADE_PLAYER__"")
               {
                  var ifPs:Array = buildCrusadePlayers();
                  return (ifIdx >= 0 && ifIdx < ifPs.length) ? ifPs[ifIdx] : -4;
               }
               return -4;
            }
            case ""collision_circle"":
            {
               var ccPs:Array = buildCrusadePlayers();
               var ccX:Number = Number(args[0] || 0);
               var ccY:Number = Number(args[1] || 0);
               var ccR:Number = Number(args[2] || 24);
               var ccT:* = args[3];
               for (var cci:int = 0; cci < ccPs.length; cci++)
               {
                  var cpw:Object = ccPs[cci];
                  if (ccT && ccT != ""__CRUSADE_PLAYER__"" && ccT != cpw && ccT != cpw.id) continue;
                  var dxp:Number = Number(cpw.x) - ccX;
                  var dyp:Number = (Number(cpw.y) - 20) - ccY;
                  if (Math.sqrt(dxp * dxp + dyp * dyp) <= ccR + 18) return cpw;
               }
               return -4;
            }
            case ""collision_rectangle"":
            {
               var crPs:Array = buildCrusadePlayers();
               var crX1:Number = Number(args[0] || 0);
               var crY1:Number = Number(args[1] || 0);
               var crX2:Number = Number(args[2] || 0);
               var crY2:Number = Number(args[3] || 0);
               var crL:Number = Math.min(crX1, crX2) - 14;
               var crR:Number = Math.max(crX1, crX2) + 14;
               var crT:Number = Math.min(crY1, crY2) - 24;
               var crB:Number = Math.max(crY1, crY2) + 24;
               var crObj:* = args[4];
               for (var cri:int = 0; cri < crPs.length; cri++)
               {
                  var rpw:Object = crPs[cri];
                  if (crObj && crObj != ""__CRUSADE_PLAYER__"" && crObj != rpw && crObj != rpw.id) continue;
                  var rpx:Number = Number(rpw.x);
                  var rpy:Number = Number(rpw.y) - 20;
                  if (rpx >= crL && rpx <= crR && rpy >= crT && rpy <= crB) return rpw;
               }
               return -4;
            }
            case ""choose"": return args.length > 0 ? args[int(Math.random() * args.length)] : 0;
            case ""random"": return Math.random() * Number(args[0] || 1);
            case ""variable_local_exists"":
            {
               var vSelf:Object = curSelf();
               return (vSelf && (String(args[0]) in vSelf)) ? 1 : 0;
            }
            case ""set_xprev"":
            {
               var sxp:* = args[0];
               if (isStruct(sxp)) sxp.xprevious = Number(args[1] || 0);
               return 0;
            }
            case ""set_yprev"":
            {
               var syp:* = args[0];
               if (isStruct(syp)) syp.yprevious = Number(args[1] || 0);
               return 0;
            }
            case ""gfx_force_splash"":
            {
               return { hspeed: 0, vspeed: 0, destroyed: true };
            }
            case ""sprite_exists"": return resolveCrusadeSprite(args[0]) ? 1 : 0;
            case ""merge_color"": return int(args[0]);
            case ""effect_create_above"": return 0;
            case ""event_user"":
            {
               if (m_isCrusade && m_eventUserDepth < 8)
               {
                  var uIdx:int = int(args.length > 0 ? args[0] : 0);
                  var uAst:Array = m_scripts[""crusade_user"" + uIdx] as Array;
                  if (uAst)
                  {
                     m_eventUserDepth++;
                     try
                     {
                        execScript(uAst, curSelf());
                     }
                     finally
                     {
                        m_eventUserDepth--;
                     }
                  }
               }
               return 0;
            }
         }
         return 0;
      }

      private function syncCrusadeCameraBgVisible(bgIdx:int, vis:Boolean) : void
      {
         try
         {
            var st:* = SSF2API.getStage();
            var bgs:Array = st ? (st.getCameraBackgrounds() as Array) : null;
            if (bgs && bgIdx >= 0 && bgIdx < bgs.length && bgs[bgIdx] && bgs[bgIdx].mc)
            {
               bgs[bgIdx].mc.visible = vis;
            }
         }
         catch (e:*) {}
      }

      private function evalEase(kind:int, args:Array) : Number
      {
         var a:Number = Number(args[0] || 0);
         var b:Number = Number(args[1] || 0);
         var t:Number = Number(args[2] || 0);
         var d:Number = Math.max(0.0001, Number(args[3] || 1));
         var p:Number = t / d;
         if (p < 0) p = 0;
         if (p > 1) p = 1;
         var k:Number = p;
         if (kind == 1) k = -(Math.cos(Math.PI * p) - 1) * 0.5;
         else if (kind == 2) k = Math.sin(p * Math.PI * 0.5);
         else if (kind == 3) k = Math.sqrt(Math.max(0, 1 - Math.pow(p - 1, 2)));
         else if (kind == 4) k = 1 - Math.pow(1 - p, 4);
         else if (kind == 5) k = p * p * p * p;
         else if (kind == 6) k = p < 0.5 ? (8 * p * p * p * p) : (1 - Math.pow(-2 * p + 2, 4) * 0.5);
         else if (kind == 7) k = p >= 1 ? 1 : (1 - Math.pow(2, -10 * p));
         else if (kind == 8) k = 2.70158 * p * p * p - 1.70158 * p * p;
         else if (kind == 9) k = 1 + 2.70158 * Math.pow(p - 1, 3) + 1.70158 * Math.pow(p - 1, 2);
         else if (kind == 10)
         {
            var c2:Number = 1.70158 * 1.525;
            k = p < 0.5
               ? (Math.pow(2 * p, 2) * ((c2 + 1) * 2 * p - c2)) * 0.5
               : (Math.pow(2 * p - 2, 2) * ((c2 + 1) * (p * 2 - 2) + c2) + 2) * 0.5;
         }
         return a + (b - a) * k;
      }

      private function setBgData(layerIdx:int, prop:int, val:Number) : Number
      {
         var layers:Array = m_root ? (m_root.worldLayers as Array) : null;
         if (!layers) return 0;
         var i:int = 0;
         for (i = 0; i < layers.length; i++)
         {
            var s:Object = layers[i];
            if (int(s.layerIdx) != layerIdx) continue;
            if (prop == 1)
            {
               s.roaX = val;
               s.baseX = Number(s.origBaseX) + (val - Number(s.origRoaX)) * m_gmlScale;
            }
            else if (prop == 2)
            {
               s.roaY = val;
               s.baseY = Number(s.origBaseY) + (val - Number(s.origRoaY)) * m_gmlScale;
            }
            else if (prop == 3) s.parX = val;
            else if (prop == 4) s.parY = val;
            else if (prop == 5) s.autoX = val * 2.0 * m_gmlScale;
            else if (prop == 6) s.autoY = val * 2.0 * m_gmlScale;
            else if (prop == 7) s.ticks = val <= 0 ? 999999 : Math.max(1, int(Math.round(50.0 / val)));
         }
         return 0;
      }

      private function getBgData(layerIdx:int, prop:int) : Number
      {
         var layers:Array = m_root ? (m_root.worldLayers as Array) : null;
         if (!layers) return 0;
         var i:int = 0;
         for (i = 0; i < layers.length; i++)
         {
            var s:Object = layers[i];
            if (int(s.layerIdx) != layerIdx) continue;
            if (prop == 1) return Number(s.roaX || 0);
            if (prop == 2) return Number(s.roaY || 0);
            if (prop == 3) return s.parX;
            if (prop == 4) return s.parY;
            if (prop == 5) return s.autoX / (2.0 * m_gmlScale);
            if (prop == 6) return s.autoY / (2.0 * m_gmlScale);
            if (prop == 7) return s.ticks >= 900000 ? 0 : (50.0 / Math.max(1, s.ticks));
         }
         return 0;
      }

      private function setHitboxVal(atk:int, hnum:int, stat:int, val:*) : int
      {
         if (!m_hitboxTemplates[atk]) m_hitboxTemplates[atk] = {};
         if (!m_hitboxTemplates[atk][hnum]) m_hitboxTemplates[atk][hnum] = {};
         m_hitboxTemplates[atk][hnum][stat] = val;
         return 0;
      }

      private function spawnHitbox(atk:int, hnum:int, x:Number, y:Number) : Object
      {
         var hasTpl:Boolean = Boolean(m_hitboxTemplates[atk] && m_hitboxTemplates[atk][hnum]);
         var tpl:Object = hasTpl ? m_hitboxTemplates[atk][hnum] : {};
         var hb:Object = {
            _uid: m_nextId++,
            kind: ""hb"",
            owner: curSelf(),
            attack: atk,
            hbox_num: hnum,
            orig_player: 5,
            player: 5,
            x: x,
            y: y,
            hsp: (tpl[28] !== undefined) ? Number(tpl[28]) : 0,
            vsp: (tpl[29] !== undefined) ? Number(tpl[29]) : 0,
            grav: (tpl[24] !== undefined) ? Number(tpl[24]) : 0,
            air_friction: (tpl[25] !== undefined) ? Number(tpl[25]) : 0,
            ground_friction: (tpl[26] !== undefined) ? Number(tpl[26]) : 0,
            hitbox_timer: 0,
            hitbox_type: int(tpl[1] || 1),
            length: (tpl[4] !== undefined) ? int(tpl[4]) : (hasTpl ? 60 : 4),
            width: Number(tpl[7] || 24),
            height: Number(tpl[8] || 24),
            damage: (tpl[11] !== undefined) ? Number(tpl[11]) : (hasTpl ? 2 : 6),
            angle: (tpl[12] !== undefined) ? Number(tpl[12]) : (hasTpl ? 45 : 85),
            bkb: (tpl[13] !== undefined) ? Number(tpl[13]) : (hasTpl ? 4 : 7),
            kb_scale: (tpl[14] !== undefined) ? Number(tpl[14]) : (hasTpl ? 0.2 : 0.45),
            hitpause: (tpl[16] !== undefined) ? Number(tpl[16]) : 3,
            extra_hitpause: (tpl[17] !== undefined) ? Number(tpl[17]) : 0,
            hitpause_growth: (tpl[18] !== undefined) ? Number(tpl[18]) : 0,
            hit_effect: tpl[19],
            sound_effect: tpl[20] ? String(tpl[20]) : null,
            angle_flipper: int(tpl[21] || 0),
            hit_lockout: (tpl[23] !== undefined) ? int(tpl[23]) : (hasTpl ? 24 : 30),
            sprite_index: isStruct(tpl[30]) ? tpl[30] : null,
            img_spd: Number(tpl[32] || 0.25),
            wall_behavior: (tpl[33] !== undefined) ? int(tpl[33]) : 1,
            ground_behavior: (tpl[34] !== undefined) ? int(tpl[34]) : 1,
            destroy_fx: tpl[35],
            enemy_behavior: (tpl[37] !== undefined) ? int(tpl[37]) : 0,
            image_index: 0,
            image_xscale: 2,
            image_yscale: 2,
            image_alpha: 1,
            image_angle: 0,
            can_hit: {},
            destroyed: false,
            deadAck: false
         };
         hb.id = hb;
         m_hitboxes.push(hb);
         return hb;
      }

      private function spawnExplosionOrFx(rx:Number, ry:Number, fxSpec:*, fallbackColor:uint = 0xFFAA33) : void
      {
         if (isStruct(fxSpec) && fxSpec.sprite)
         {
            m_hitfx.push({ x: rx, y: ry, hsp: 0, vsp: 0, timer: 0, length: int(fxSpec.length || 18), sprite_index: fxSpec.sprite, player: 5, hit_fx: fxSpec, spr_dir: 1, image_xscale: 2, image_yscale: 2, depth: -90, destroyed: false });
            return;
         }
         m_procFx.push({ x: rx, y: ry, timer: 0, length: 12, color: fallbackColor, destroyed: false });
      }

      private function checkPointMeeting(px:Number, py:Number, target:*) : Boolean
      {
         if (!isStruct(target)) return false;
         var mSpr:Object = isStruct(target.mask_index) ? target.mask_index : (isStruct(target.sprite_index) ? target.sprite_index : null);
         var sx:Number = Math.abs(Number(target.image_xscale !== undefined ? target.image_xscale : 1));
         var sy:Number = Math.abs(Number(target.image_yscale !== undefined ? target.image_yscale : 1));
         var ts:Number = (mSpr && mSpr.texScale) ? Math.max(1, Number(mSpr.texScale)) : 1;
         var tw:Number = (mSpr && mSpr.fw) ? (Number(mSpr.fw) / ts) * sx : 64;
         var th:Number = (mSpr && mSpr.fh) ? (Number(mSpr.fh) / ts) * sy : 24;
         var ox:Number = (mSpr && mSpr.ox !== undefined) ? Number(mSpr.ox) * sx : tw * 0.5;
         var oy:Number = (mSpr && mSpr.oy !== undefined) ? Number(mSpr.oy) * sy : 0;
         var left:Number = Number(target.x || 0) - ox;
         var top:Number = Number(target.y || 0) - oy;
         return px >= left - 4 && px <= left + tw + 4 && py >= top - 8 && py <= top + th + 8;
      }

      private function checkObjMeeting(selfObj:Object, px:Number, py:Number, target:*) : Boolean
      {
         if (target === -13)
         {
            var ps:Array = buildPlayersList();
            var i:int = 0;
            for (i = 0; i < ps.length; i++)
            {
               if (Math.abs(ps[i].x - px) < 36 && Math.abs((ps[i].y - 20) - py) < 36) return true;
            }
            return false;
         }
         if (target is String)
         {
            var tk:String = String(target).toLowerCase();
            if (tk == ""par_block"" || tk == ""obj_solid"" || tk == ""par_jumpthrough"" || tk == ""obj_platform"")
            {
               var sm:Object = (m_useAether && m_cfg && m_cfg.aetherLayout && m_cfg.aetherLayout.solidMask)
                  ? m_cfg.aetherLayout.solidMask : (m_cfg ? m_cfg.solidMask : null);
               var pm:Array = (m_useAether && m_cfg && m_cfg.aetherLayout && m_cfg.aetherLayout.platMasks)
                  ? (m_cfg.aetherLayout.platMasks as Array) : (m_cfg && m_cfg.platMasks ? (m_cfg.platMasks as Array) : null);
               var incPlat:Boolean = (tk == ""par_jumpthrough"" || tk == ""obj_platform"");
               var useSolid:Object = incPlat ? null : sm;
               var dx:Number = px - Number(selfObj ? selfObj.x : px);
               var dy:Number = py - Number(selfObj ? selfObj.y : py);
               var bl:Number = selfObj ? getBbox(selfObj, 0) + dx : px - 12;
               var br:Number = selfObj ? getBbox(selfObj, 1) + dx : px + 12;
               var bt:Number = selfObj ? getBbox(selfObj, 2) + dy : py - 12;
               var bb:Number = selfObj ? getBbox(selfObj, 3) + dy : py + 12;
               var cx:Number = (bl + br) * 0.5;
               var cy:Number = (bt + bb) * 0.5;
               return hitsTerrainAt(cx, bb, incPlat, useSolid, pm)
                  || hitsTerrainAt(bl + 2, bb, incPlat, useSolid, pm)
                  || hitsTerrainAt(br - 2, bb, incPlat, useSolid, pm)
                  || hitsTerrainAt(cx, cy, incPlat, useSolid, pm);
            }
         }
         return false;
      }

      private function findInstancePlace(selfObj:Object, px:Number, py:Number, target:*) : *
      {
         var i:int = 0;
         if (target === -11)
         {
            for (i = 0; i < m_hitboxes.length; i++)
            {
               var hb:Object = m_hitboxes[i];
               if (!hb || hb.destroyed || hb === selfObj) continue;
               if (Math.abs(Number(hb.x || 0) - px) <= 28 && Math.abs(Number(hb.y || 0) - py) <= 28)
                  return hb;
            }
            return -4;
         }
         if (target === -13)
         {
            var ps:Array = buildPlayersList();
            for (i = 0; i < ps.length; i++)
            {
               if (Math.abs(ps[i].x - px) < 36 && Math.abs((ps[i].y - 20) - py) < 36) return ps[i];
            }
            return -4;
         }
         return -4;
      }

      private function findNearestPlayer(px:Number, py:Number) : Object
      {
         var ps:Array = buildPlayersList();
         var best:Object = null;
         var bestD:Number = 1e12;
         var i:int = 0;
         for (i = 0; i < ps.length; i++)
         {
            var d:Number = Math.pow(ps[i].x - px, 2) + Math.pow(ps[i].y - py, 2);
            if (d < bestD) { bestD = d; best = ps[i]; }
         }
         return best || { x: m_roomW * 0.5, y: m_roomH * 0.5 };
      }

      private function allocBmp(bmd:BitmapData) : Bitmap
      {
         var bmp:Bitmap;
         if (m_bmpUsed < m_bmpPool.length)
         {
            bmp = m_bmpPool[m_bmpUsed] as Bitmap;
            bmp.bitmapData = bmd;
            bmp.transform.colorTransform = m_identCt;
            bmp.transform.matrix = m_identMat;
         }
         else
         {
            bmp = new Bitmap(bmd, ""always"", false);
            m_bmpPool.push(bmp);
         }
         m_bmpUsed++;
         return bmp;
      }

      private function allocShape() : Shape
      {
         var sh:Shape;
         if (m_shapeUsed < m_shapePool.length)
         {
            sh = m_shapePool[m_shapeUsed] as Shape;
            sh.graphics.clear();
         }
         else
         {
            sh = new Shape();
            m_shapePool.push(sh);
         }
         m_shapeUsed++;
         return sh;
      }

      private function drawSpriteExt(spr:Object, imgIdx:Number, rx:Number, ry:Number, sx:Number, sy:Number, rot:Number, col:uint, alpha:Number) : void
      {
         if (!isStruct(spr) || alpha <= 0.01) return;
         var bmd:BitmapData = StagePackRuntime.getSpriteFrame(spr, int(Math.floor(imgIdx)));
         if (!bmd) return;
         var bmp:Bitmap = allocBmp(bmd);
         var ts:Number = Math.max(1, Number(spr.texScale || 1));
         var ox:Number = Number(spr.ox || 0) * ts;
         var oy:Number = Number(spr.oy || 0) * ts;
         m_mat.identity();
         m_mat.translate(-ox, -oy);
         m_mat.scale((sx * m_gmlScale) / ts, (sy * m_gmlScale) / ts);
         if (rot != 0) m_mat.rotate(-rot * Math.PI / 180.0);
         m_mat.translate((rx - m_roomW * 0.5) * m_gmlScale, (ry - m_roomH * 0.5) * m_gmlScale);
         bmp.transform.matrix = m_mat;
         bmp.alpha = alpha > 1 ? 1 : alpha;
         if (m_fogEnabled)
         {
            var r:Number = ((m_fogColor >> 16) & 0xFF) / 255.0;
            var g:Number = ((m_fogColor >> 8) & 0xFF) / 255.0;
            var b:Number = (m_fogColor & 0xFF) / 255.0;
            m_ct.redMultiplier = 0;
            m_ct.greenMultiplier = 0;
            m_ct.blueMultiplier = 0;
            m_ct.alphaMultiplier = bmp.alpha;
            m_ct.redOffset = r * 255;
            m_ct.greenOffset = g * 255;
            m_ct.blueOffset = b * 255;
            m_ct.alphaOffset = 0;
            bmp.transform.colorTransform = m_ct;
         }
         m_drawTarget.addChild(bmp);
      }

      private function drawSpriteTiledExt(spr:Object, imgIdx:Number, rx:Number, ry:Number, sx:Number, sy:Number, alpha:Number) : void
      {
         if (!isStruct(spr) || alpha <= 0.01) return;
         var bmd:BitmapData = StagePackRuntime.getSpriteFrame(spr, int(Math.floor(imgIdx)));
         if (!bmd) return;
         var sh:Shape = allocShape();
         var ts:Number = Math.max(1, Number(spr.texScale || 1));
         var ssx:Number = (sx * m_gmlScale) / ts;
         var ssy:Number = (sy * m_gmlScale) / ts;
         var spanW:Number = Math.max(1, bmd.width * Math.abs(ssx));
         var spanH:Number = Math.max(1, bmd.height * Math.abs(ssy));
         var dx:Number = (((rx - m_roomW * 0.5) * m_gmlScale) % spanW);
         var dy:Number = (((ry - m_roomH * 0.5) * m_gmlScale) % spanH);
         sh.x = dx;
         sh.y = dy;
         sh.scaleX = ssx;
         sh.scaleY = ssy;
         sh.alpha = alpha > 1 ? 1 : alpha;
         sh.graphics.beginBitmapFill(bmd, null, true, false);
         sh.graphics.drawRect(-640, -380, 1280, 760);
         sh.graphics.endFill();
         m_drawTarget.addChild(sh);
      }
   }
}
";
    }
}
