using System.Collections.Generic;
using HarmonyLib;
using Smooth;
using GameMod.Overrides;
using GameMod.Perf;
using UnityEngine.Networking;

namespace GameMod.Hooks
{
    [HarmonyPatch(typeof(SmoothSync), "FixedUpdate")]
    class SmoothSync_FixedUpdate
    {
        static void Postfix(SmoothSync __instance)
        {
            ItemSmoothRest.RestWhenSettled(__instance);
        }
    }

    [HarmonyPatch(typeof(SmoothSync), "SendStateToNonOwners")]
    class SmoothSync_SendStateToNonOwners_Override
    {
        [HarmonyPriority(Priority.Last)]
        static bool Prefix(SmoothSync __instance, MessageBase state, NetworkIdentity ___netID)
        {
            SmoothSyncOverride.SendStateToNonOwners(__instance, ___netID, state);
            return false;
        }
    }

    [HarmonyPatch(typeof(SmoothSync), "addState")]
    class SmoothSync_addState
    {
        static void Postfix(SmoothSync __instance, State state)
        {
            ItemSmoothRest.WakeWhenMoved(__instance, state);
        }
    }

    [HarmonyPatch(typeof(SmoothSync), "HandleSyncFromServerToNonOwners")]
    class SmoothSync_HandleSyncFromServerToNonOwners
    {
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            return SmoothStateReuse.ReuseReceivedNetworkState(instructions);
        }
    }
}
