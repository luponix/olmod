using HarmonyLib;
using Overload;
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

        internal static void UpdateSoundCooldowns(float[] cooldowns) {
            float elapsed = RUtility.FRAMETIME_UI;
            for (int i = 0; i < cooldowns.Length; i++) {
                if (cooldowns[i] > 0f) {
                    cooldowns[i] -= elapsed;
                }
            }
        }

        internal static void TurnOffRenderers(GameObject go) {
            if (!GameplayManager.IsDedicatedServer()) {
                return;
            }
            foreach (Renderer renderer in go.GetComponentsInChildren<Renderer>(true)) {
                renderer.enabled = false;
            }
        }

        internal static void TurnOffShipLights(PlayerShip ship) {
            if (!GameplayManager.IsDedicatedServer()) {
                return;
            }
            foreach (Light light in ship.GetComponentsInChildren<Light>(true)) {
                light.gameObject.SetActive(false);
            }
        }

        internal static void TurnOffItemLight(Light light) {
            if (light != null && GameplayManager.IsDedicatedServer()) {
                light.enabled = false;
            }
        }

        internal static void DisableSceneLights() {
            if (!GameplayManager.IsDedicatedServer()) {
                return;
            }
            foreach (Light light in Resources.FindObjectsOfTypeAll<Light>()) {
                if (light.gameObject.scene.IsValid()) {
                    light.enabled = false;
                }
            }
        }

        internal static bool PlayParticleElement(bool exp_ignore, GameObject go, ParticleSystem[] systems, Explosion exp, ExplosionLite exp_lite, Robot robot, ref bool alive) {
            if (!GameplayManager.IsDedicatedServer()) {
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
