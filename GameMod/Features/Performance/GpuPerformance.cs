using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using HighlightingSystem;
using Overload;
using UnityEngine;
using UnityEngine.Rendering;
using UnityStandardAssets.ImageEffects;

namespace GameMod
{
    // GPU performance optimizations, all in one file.
    //
    //   IDLE FX SKIP         - stops paying for helper cameras and full-screen
    //                          effect passes that are not doing anything.
    //   DISABLE REFLECTIONS  - drops the deferred reflection shader pass.
    //
    // DISABLE REFLECTIONS applies and reverts live. It is stored per pilot
    // through olmod's ModPrefs (the "<pilot>.xprefsmod" file), written from a
    // ModPrefs.Flush prefix and read from a ModPrefs.Load postfix so the
    // ordering against MPSetup's own pass is deterministic.

    static class GpuPerf
    {
        public const string KEY_REFL_OFF = "GFX_PERF_REFL_OFF";

        public static int deferredReflVal = 0;

        // GamePreferences.Load clears the table first, so a pilot with no
        // olmod prefs file simply falls back to the defaults above.
        public static void LoadPrefs()
        {
            deferredReflVal = ModPrefs.GetInt(KEY_REFL_OFF, deferredReflVal) == 1 ? 1 : 0;
            DeferredReflections.Apply();
        }

        public static void StorePrefs()
        {
            ModPrefs.SetInt(KEY_REFL_OFF, deferredReflVal);
        }

        // The PERFORMANCE page of ADVANCED GRAPHICS OPTIONS.  The menu itself is
        // owned by Menus.cs, which paginates it; this is only the one page.

        public static void DrawPage(UIElement uie, ref Vector2 position)
        {
            uie.SelectAndDrawStringOptionItem(Loc.LS("DISABLE REFLECTIONS"), position, 0, MenuManager.GetToggleSetting(deferredReflVal), Loc.LS("DISABLES THE DEFERRED REFLECTIONS RENDER PASS"));
        }

        public static void HandleSelection(int selection)
        {
            if (selection != 0)
                return;
            deferredReflVal = 1 - deferredReflVal;
            DeferredReflections.Apply();
            MenuManager.PlayCycleSound(1f, UIManager.m_select_dir);
        }

        internal static void OnGameManagerUpdate()
        {
            if (GameplayManager.IsDedicatedServer()) return;
            IdleFxSkip.Tick();
        }
    }

    // ------------------------------------------------------------------
    // IDLE FX SKIP
    // ------------------------------------------------------------------

    static class IdleFxSkip
    {
        private static RadialBlur radialBlur;
        private static DrunkBlur drunkBlur;
        private static Camera flareCam;
        private static ProFlareBatch viewerBatch;
        private static ProFlareBatch[] flareBatches;
        private static int trimRefresh;
        private static int lastScreenW;
        private static int lastScreenH;

        public static void RegisterCamera(Camera cam, ProFlareBatch pfb)
        {
            viewerBatch = pfb;
            radialBlur = cam.GetComponent<RadialBlur>();
            drunkBlur = cam.GetComponent<DrunkBlur>();
        }

        private static void RefreshFlareRefs()
        {
            flareCam = null;
            PlayerShip ship = GameManager.m_player_ship;
            if (ship != null && ship.m_flare_cam_object != null)
                flareCam = ship.m_flare_cam_object.GetComponentInChildren<Camera>();
            flareBatches = Object.FindObjectsOfType<ProFlareBatch>();
        }

        private static bool BatchVisible(ProFlareBatch fb)
        {
            if (fb == null)
                return false;
            List<FlareData> list = fb.FlaresList;
            for (int i = 0, n = list.Count; i < n; i++)
                if (list[i] != null && list[i].flare != null && list[i].flare.isVisible)
                    return true;
            return false;
        }

        private static bool AnyFlareVisible()
        {
            if (BatchVisible(viewerBatch))
                return true;
            if (flareBatches == null)
                return true;
            for (int i = 0; i < flareBatches.Length; i++)
                if (flareBatches[i] != viewerBatch && BatchVisible(flareBatches[i]))
                    return true;
            return false;
        }

        public static void Tick()
        {
            // UIManager raycasts mouse clicks through this camera; a disabled camera's
            // screen rect goes stale on window resize, so let it render one frame after one.
            bool resized = Screen.width != lastScreenW || Screen.height != lastScreenH;
            if (resized)
            {
                lastScreenW = Screen.width;
                lastScreenH = Screen.height;
            }
            Camera colCam = UIManager.gm != null ? UIManager.gm.m_ui_collision_camera : null;
            if (colCam != null)
            {
                bool want = resized;
                if (colCam.enabled != want)
                    colCam.enabled = want;
            }
            if (flareCam != null && !GameplayManager.VRActive)
            {
                bool want = AnyFlareVisible();
                if (flareCam.enabled != want)
                    flareCam.enabled = want;
            }
            if (radialBlur != null)
            {
                bool want = radialBlur.blurStrength > 0f;
                if (radialBlur.enabled != want)
                    radialBlur.enabled = want;
            }
            if (drunkBlur != null)
            {
                bool want = drunkBlur.strength > 0f || drunkBlur.overbrighten != 1f;
                if (drunkBlur.enabled != want)
                    drunkBlur.enabled = want;
            }
            if (--trimRefresh <= 0)
            {
                foreach (Camera c in Camera.allCameras)
                    c.eventMask = 0;
                if (GameManager.m_player_ship != null)
                    GameManager.m_player_ship.useGUILayout = false;
                RefreshFlareRefs();
                trimRefresh = 120;
            }
        }

        internal static void RegisterViewerCamera(Viewer __instance)
        {
            if (__instance.c_camera != null)
                IdleFxSkip.RegisterCamera(__instance.c_camera, __instance.c_pfb);
        }

        // The highlighting system re-renders its buffer every frame even when no
        // highlighter is on screen; clear it once and skip the pass until one is.
        private static readonly FieldInfo _highlighters = AccessTools.Field(typeof(Highlighter), "highlighters");
        private static readonly HashSet<int> armed = new HashSet<int>();
        private static readonly Dictionary<Highlighter, Renderer> renderers = new Dictionary<Highlighter, Renderer>();

        private static bool AnyHighlighterVisible(HashSet<Highlighter> hs)
        {
            foreach (Highlighter h in hs)
            {
                if (h == null)
                    continue;
                Renderer r;
                if (!renderers.TryGetValue(h, out r))
                    renderers[h] = r = h.GetComponentInChildren<Renderer>();
                if (r == null || !r.gameObject.activeInHierarchy || r.isVisible)
                    return true;
            }
            if (renderers.Count > hs.Count * 4 + 16)
                renderers.Clear();
            return false;
        }

        internal static bool SkipIdleHighlighting(HighlightingBase __instance,
            CommandBuffer ___renderBuffer, RenderTexture ___highlightingBuffer)
        {
            int id = __instance.GetInstanceID();
            HashSet<Highlighter> hs = (HashSet<Highlighter>)_highlighters.GetValue(null);
            if (hs == null || (hs.Count > 0 && AnyHighlighterVisible(hs)))
            {
                armed.Remove(id);
                return true;
            }
            if (___renderBuffer == null || ___highlightingBuffer == null || !___highlightingBuffer.IsCreated())
                return true;
            if (!armed.Contains(id))
            {
                ___renderBuffer.Clear();
                RenderTexture prev = RenderTexture.active;
                RenderTexture.active = ___highlightingBuffer;
                GL.Clear(true, true, Color.clear);
                RenderTexture.active = prev;
                armed.Add(id);
            }
            return false;
        }
    }

    // ------------------------------------------------------------------
    // DISABLE REFLECTIONS
    // ------------------------------------------------------------------

    static class DeferredReflections
    {
        private static bool forced;
        private static BuiltinShaderMode savedMode = BuiltinShaderMode.UseBuiltin;

        public static void Apply()
        {
            if (GameplayManager.IsDedicatedServer())
                return;
            if (GpuPerf.deferredReflVal == 1)
            {
                if (!forced)
                {
                    savedMode = GraphicsSettings.GetShaderMode(BuiltinShaderType.DeferredReflections);
                    forced = true;
                }
                GraphicsSettings.SetShaderMode(BuiltinShaderType.DeferredReflections, BuiltinShaderMode.Disabled);
            }
            else if (forced)
            {
                GraphicsSettings.SetShaderMode(BuiltinShaderType.DeferredReflections, savedMode);
                forced = false;
            }
        }
    }
}
