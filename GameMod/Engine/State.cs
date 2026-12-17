using HarmonyLib;
using Smooth;
using GameMod.Perf;

namespace GameMod.Hooks
{
    [HarmonyPatch(typeof(State), "Lerp")]
    class State_Lerp
    {
        static bool Prefix(State start, State end, float t, ref State __result)
        {
            __result = SmoothStateReuse.Lerp(start, end, t);
            return false;
        }
    }
}
