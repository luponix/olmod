using GameMod.Overrides;
using HarmonyLib;
using Overload;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

/* NOTE: This class is meant as the central place for "cleaning up" server
 *       behavior, mainly by disabling stuff which is only neccessary on
 *       the client.
 *
 *       Currently, it only disables audio playback on the server, but
 *       I plan to add further patches later.
 */
namespace GameMod {
    static class ServerCleanup {
        internal static void PauseAudioListener() {
            if (GameplayManager.IsDedicatedServer()) {
                AudioListener.pause = true;
                Debug.Log("[Server] dedicated server: paused the AudioListener");
            }
        }

        /* enable this to hear the server's audio... 
        [HarmonyPatch(typeof(GameManager), "Update")]
        class ServerCleanup_GameManager_OverrideAudioVolume {
            static void Postfix() {
                if (GameplayManager.IsDedicatedServer()) {
                    AudioListener.volume=1.0f;
                }
            }
        }
        */

        internal static bool SkipVisuals = true;
        internal static bool SkipParticles = true;
        internal static bool SkipLights = true;
        internal static bool SkipUIMesh = true;
        internal static bool SkipItemVisuals = true;
        internal static bool SkipLocalInput = true;
        internal static bool SkipRenderers = true;
        internal static bool SkipShipEffects = true;
        internal static bool SerializePerClient = false;
        static readonly List<Light> disabledLights = new List<Light>();
        static readonly List<Renderer> disabledRenderers = new List<Renderer>();

        internal static bool DrawsVisuals() {
            return !SkipVisuals || !GameplayManager.IsDedicatedServer();
        }

        internal static void RegisterCommands() {
            uConsole.RegisterCommand("server_visuals", "Dedicated server: 0 skips UI, effect mesh, ship material and lens flare work (default), 1 does it like a client", CmdServerVisuals);
            uConsole.RegisterCommand("server_particles", "Dedicated server: 0 plays no particle systems (default), 1 plays them like a client", CmdServerParticles);
            uConsole.RegisterCommand("server_lights", "Dedicated server: 0 turns off all scene lights and light flashes (default), 1 keeps them like a client", CmdServerLights);
            uConsole.RegisterCommand("server_ui_mesh", "Dedicated server: 0 uploads no UI meshes (default), 1 uploads them on each frame like a client", CmdServerUIMesh);
            uConsole.RegisterCommand("server_items", "Dedicated server: 0 lets items sleep, without spin and light fade (default), 1 updates them like a client", CmdServerItems);
            uConsole.RegisterCommand("server_local_input", "Dedicated server: 0 reads no local input devices and scans no sound slots (default), 1 does it like a client", CmdServerLocalInput);
            uConsole.RegisterCommand("server_renderers", "Dedicated server: 0 disables the renderers of ships, items and projectiles (default), 1 keeps them like a client", CmdServerRenderers);
            uConsole.RegisterCommand("server_ship_effects", "Dedicated server: 0 updates no camera shake, flash, zoom and thrusters of ships (default), 1 does it like a client. 0 needs server_visuals 0 and server_lights 0", CmdServerShipEffects);
            uConsole.RegisterCommand("server_serialize_per_client", "Server: 0 writes each snapshot, fire and item message once for all clients (default), 1 writes it again for each client", CmdServerSerializePerClient);
        }

        static void CmdServerVisuals() {
            SkipVisuals = uConsole.GetInt() == 0;
            Debug.LogFormat("[Server] visuals={0}", SkipVisuals ? 0 : 1);
        }

        static void CmdServerParticles() {
            SkipParticles = uConsole.GetInt() == 0;
            Debug.LogFormat("[Server] particles={0}", SkipParticles ? 0 : 1);
        }

        static void CmdServerLights() {
            SkipLights = uConsole.GetInt() == 0;
            if (SkipLights) {
                DisableSceneLights();
            } else {
                foreach (Light light in disabledLights) {
                    if (light != null) {
                        light.enabled = true;
                    }
                }
                disabledLights.Clear();
            }
            foreach (PlayerShip ship in Resources.FindObjectsOfTypeAll<PlayerShip>()) {
                if (ship.gameObject.scene.IsValid()) {
                    SetShipLightsActive(ship, !SkipLights);
                }
            }
            Debug.LogFormat("[Server] lights={0}", SkipLights ? 0 : 1);
        }

        static void CmdServerUIMesh() {
            SkipUIMesh = uConsole.GetInt() == 0;
            Debug.LogFormat("[Server] ui_mesh={0}", SkipUIMesh ? 0 : 1);
        }

        internal static bool UploadsUIMesh() {
            return !SkipUIMesh || !GameplayManager.IsDedicatedServer();
        }

        static void CmdServerItems() {
            SkipItemVisuals = uConsole.GetInt() == 0;
            if (!SkipItemVisuals) {
                ItemOverride.ResumeAllSyncs();
            }
            Debug.LogFormat("[Server] items={0}", SkipItemVisuals ? 0 : 1);
        }

        internal static bool SpinsItems() {
            return !SkipItemVisuals || !GameplayManager.IsDedicatedServer();
        }

        static void CmdServerLocalInput() {
            SkipLocalInput = uConsole.GetInt() == 0;
            Debug.LogFormat("[Server] local_input={0}", SkipLocalInput ? 0 : 1);
        }

        internal static bool HasLocalUser() {
            return !SkipLocalInput || !GameplayManager.IsDedicatedServer();
        }

        internal static void UpdateSoundCooldowns(float[] cooldowns) {
            float elapsed = RUtility.FRAMETIME_UI;
            for (int i = 0; i < cooldowns.Length; i++) {
                if (cooldowns[i] > 0f) {
                    cooldowns[i] -= elapsed;
                }
            }
        }

        static void CmdServerSerializePerClient() {
            SerializePerClient = uConsole.GetInt() != 0;
            Debug.LogFormat("[Server] serialize_per_client={0}", SerializePerClient ? 1 : 0);
        }

        static void CmdServerRenderers() {
            SkipRenderers = uConsole.GetInt() == 0;
            if (SkipRenderers) {
                foreach (PlayerShip ship in Resources.FindObjectsOfTypeAll<PlayerShip>()) {
                    TurnOffSceneRenderers(ship.gameObject);
                }
                foreach (Item item in Resources.FindObjectsOfTypeAll<Item>()) {
                    TurnOffSceneRenderers(item.gameObject);
                }
                foreach (Projectile projectile in Resources.FindObjectsOfTypeAll<Projectile>()) {
                    TurnOffSceneRenderers(projectile.gameObject);
                }
            } else {
                foreach (Renderer renderer in disabledRenderers) {
                    if (renderer != null) {
                        renderer.enabled = true;
                    }
                }
                disabledRenderers.Clear();
            }
            Debug.LogFormat("[Server] renderers={0}", SkipRenderers ? 0 : 1);
        }

        static void TurnOffSceneRenderers(GameObject go) {
            if (go.scene.IsValid()) {
                TurnOffRenderers(go);
            }
        }

        internal static void TurnOffRenderers(GameObject go) {
            if (!SkipRenderers || !GameplayManager.IsDedicatedServer()) {
                return;
            }
            foreach (Renderer renderer in go.GetComponentsInChildren<Renderer>(true)) {
                if (renderer.enabled) {
                    renderer.enabled = false;
                    disabledRenderers.Add(renderer);
                }
            }
        }

        internal static void ForgetDestroyedRenderers() {
            disabledRenderers.RemoveAll(renderer => renderer == null);
        }

        static void CmdServerShipEffects() {
            SkipShipEffects = uConsole.GetInt() == 0;
            Debug.LogFormat("[Server] ship_effects={0}", SkipShipEffects ? 0 : 1);
        }

        internal static bool SimulatesShipEffects() {
            return !SkipShipEffects || DrawsVisuals() || SimulatesLights();
        }

        internal static bool SimulatesLights() {
            return !SkipLights || !GameplayManager.IsDedicatedServer();
        }

        internal static void TurnOffShipLights(PlayerShip ship) {
            if (!SimulatesLights()) {
                SetShipLightsActive(ship, false);
            }
        }

        static void SetShipLightsActive(PlayerShip ship, bool active) {
            foreach (Light light in ship.GetComponentsInChildren<Light>(true)) {
                light.gameObject.SetActive(active);
            }
        }

        internal static void TurnOffItemLight(Light light) {
            if (light != null && light.enabled && !SimulatesLights()) {
                light.enabled = false;
                disabledLights.Add(light);
            }
        }

        internal static void DisableSceneLights() {
            if (SimulatesLights()) {
                return;
            }
            disabledLights.RemoveAll(light => light == null);
            foreach (Light light in Resources.FindObjectsOfTypeAll<Light>()) {
                if (light.enabled && light.gameObject.scene.IsValid()) {
                    light.enabled = false;
                    disabledLights.Add(light);
                }
            }
        }

        internal static bool SimulatesParticles() {
            return !SkipParticles || !GameplayManager.IsDedicatedServer();
        }

        internal static bool PlayParticleElement(bool exp_ignore, GameObject go, ParticleSystem[] systems, Explosion exp, ExplosionLite exp_lite, Robot robot, ref bool alive) {
            if (SimulatesParticles()) {
                return true;
            }
            alive = true;
            go.SetActive(true);
            foreach (ParticleSystem system in systems) {
                system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            if (!exp_ignore) {
                if (exp) {
                    exp.ParticleBegin(robot);
                } else if (exp_lite) {
                    exp_lite.ParticleBegin();
                }
            } else if (exp) {
                exp.CreateFlash();
            } else if (exp_lite) {
                exp_lite.CreateFlash();
            }
            return false;
        }

        internal static bool SuppressAudioSlot(ref int __result) {
            // tell the server we are sorry, but we don't have any audio channels left...
            if (GameplayManager.IsDedicatedServer()) {
                __result = -1;
                //Debug.Log("XXXXX audio playback suppressed on server");
                return false;
            }
            return true;
        }

        internal static bool SuppressPlayMusic() {
            // suppress PlayMusic requests on the server...
            if (GameplayManager.IsDedicatedServer()) {
                return false;
            }
            return true;
        }

        // Don't show level loading screen on server, which is prone to crashing.
        private static FieldInfo _MenuManager_m_seconds_waiting_for_gi_covergence = typeof(MenuManager).GetField("m_seconds_waiting_for_gi_covergence", BindingFlags.Static | BindingFlags.NonPublic);
        private static MethodInfo _MenuManager_ResetBackStack = AccessTools.Method(typeof(MenuManager), "ResetBackStack");
        internal static bool SkipLoadingScreen(bool returning_from_secret) {
            if (!GameplayManager.IsDedicatedServer() || MenuManager.m_menu_sub_state != MenuSubState.INIT) {
                return true;
            }

            MenuManager.m_returning_from_secret = returning_from_secret;
            GameplayManager.m_game_time_mission = (float)GameplayManager.m_game_time_mission + (Time.realtimeSinceStartup - GameplayManager.m_between_level_start);
            if (GameplayManager.LevelIsLoading()) {
                GameplayManager.CompleteLevelLoad();
            }
            if (GameplayManager.LevelIsLoading()) {
                GameplayManager.CompleteLevelLoad();
            } else {
                GameplayManager.LoadLevel(GameplayManager.m_level_info);
                GameplayManager.AllowSceneActivation();
            }
            MenuManager.m_menu_sub_state = MenuSubState.ACTIVE;
            _MenuManager_m_seconds_waiting_for_gi_covergence.SetValue(null, 0f);
            _MenuManager_ResetBackStack.Invoke(null, new object[] { });

            return false;
        }
    }
}
