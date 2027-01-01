using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using System.Reflection;
using System;
using GameMod.Overrides;
using GameMod.Perf;
using GameMod.Replay;
using HarmonyLib;
using Overload;
using UnityEngine.Networking;
using UnityEngine;

namespace GameMod.Hooks
{
    [HarmonyPatch(typeof(UIManager), "Draw")]
    class ServerCleanup_UIManager_Draw
    {
        static bool Prefix()
        {
            return !GameplayManager.IsDedicatedServer();
        }
    }

    [HarmonyPatch(typeof(UIManager), "CreateOverlayElement")]
    class Postgame_UIManager_CreateOverlayElement
    {
        static bool Prefix(int slot, ref UIElementType ut)
        {
            return Postgame.KeepMatchOverScreen(slot, ref ut);
        }
    }

    [HarmonyPatch(typeof(UIManager), "DrawMultiplayerNames")]
    class MPObserver_UIManager_DrawMultiplayerName
    {
        static void Postfix()
        {
            MPObserver.OnDrawMultiplayerNames();
        }

        static IEnumerable<CodeInstruction> Transpiler(ILGenerator ilGen, IEnumerable<CodeInstruction> instructions)
        {
            return MPObserver.TranspileDrawMultiplayerNames(ilGen, instructions);
        }
    }

    [HarmonyPatch(typeof(UIManager), "DrawMpPlayerArrow")]
    class MPObserver_UIManager_DrawMpPlayerArrow
    {
        static bool Prefix(Player player)
        {
            return MPObserver.OnDrawMpPlayerArrow(player);
        }
    }

    [HarmonyPatch(typeof(UIManager), "DrawMpPlayerName")]
    class MPObserver_UIManager_DrawMpPlayerName
    {
        static void Postfix(Player player, Vector2 offset)
        {
            MPObserver.OnDrawMpPlayerName(player, offset);
        }
    }

    [HarmonyPatch(typeof(Overload.UIManager), "ChooseMpColor")]
    class MPTeamsMpColor
    {
        static bool Prefix(MpTeam team, ref Color __result)
        {
            return MPTeams.BeforeChooseMpColor(team, ref __result);
        }
    }

    [HarmonyPatch(typeof(UIManager), "DrawMultiplayerNames")]
    class MatchModeRace_UIManager_DrawMultiplayerNames
    {
        static bool Prefix()
        {
            return Race.BeforeDrawMultiplayerNames();
        }
    }

    [HarmonyPatch(typeof(UIManager), "DrawOverlay")]
    class FixWidescreenDeathBars_UIManager_DrawOverlay
    {
        static IEnumerable<CodeInstruction> Transpiler(ILGenerator ilGen, IEnumerable<CodeInstruction> instructions)
        {
            return FixWidescreenDeathBars.TranspileDrawOverlay(ilGen, instructions);
        }
    }

    [HarmonyPatch(typeof(UIManager), "GenerateUICollisionMesh")]
    class UIMeshColliderNoRender_GenerateUICollisionMesh
    {
        private static void Postfix()
        {
            UIMeshColliderNoRender.DisableCollisionLayerRenderer();
        }
    }

    [HarmonyPatch(typeof(UIManager), "Draw")]
    class UIManager_Draw_Override
    {
        [HarmonyPriority(Priority.Last)]
        static bool Prefix()
        {
            UIManagerOverride.Draw();
            return false;
        }
    }

    [HarmonyPatch(typeof(UIManager), "DrawMpPlayerArrow")]
    internal class MPTeamsEnemyArrow
    {
        private static void Postfix(Player player, Vector2 offset)
        {
            global::GameMod.MPTeamsEnemyArrow.DrawEnemyMarker(player, offset);
        }
    }

    [HarmonyPatch(typeof(UIManager), "DrawFullScreenEffects")]
    class MPDamageEffects_UIManager_DrawFullScreenEffects
    {
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> codes)
        {
            return MPDamageEffects.TranspileDamageAlpha(codes);
        }
    }

    [HarmonyPatch(typeof(UIManager), "DrawMpPlayerName")]
    class MPPlayerDistinction_UIManager_DrawMpPlayerName
    {
        static bool Prefix(Player player, ref Vector2 offset)
        {
            return MPColoredPlayerNames.DrawLargerPlayerName(player, ref offset);
        }
    }

    [HarmonyPatch(typeof(UIManager), "UpdateEyePositionBuffer")]
    class UIManager_UpdateEyePositionBuffer
    {
        static bool Prepare()
        {
            return TobiiStubGaze.HostIsStub();
        }

        static bool Prefix()
        {
            return TobiiStubGaze.SkipGazePoll();
        }
    }

    [HarmonyPatch(typeof(UIManager), "Update")] // UpdateEyePositionBuffer
    class ServerLogReduceTobii
    {
        static bool Prefix()
        {
            return MatchmakerLog.ShouldUpdateUIManager();
        }
    }

    [HarmonyPatch(typeof(UIManager), "PushedDir")]
    class MPAudioTaunts_UIManager_PushedDir
    {
        static bool Prefix(ref bool __result)
        {
            return MPAudioTaunts.AClient.UIManagerPushedDirPrefix(ref __result);
        }
    }

    [HarmonyPatch(typeof(UIManager), "DrawOverlay")]
    class Hud_UIManager_DrawOverlay
    {
        static void Postfix()
        {
            Hud.UIManagerDrawOverlayPostfix();
        }
    }
}
