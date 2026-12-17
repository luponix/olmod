using System.Collections.Generic;
using HarmonyLib;
using Smooth;
using GameMod.Perf;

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
