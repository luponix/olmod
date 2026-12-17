using System.Reflection;
using HarmonyLib;
using GameMod.Perf;

namespace GameMod.Hooks
{
    [HarmonyPatch]
    class NetworkScene_ctor
    {
        static MethodBase TargetMethod()
        {
            return AccessTools.Constructor(NetworkIdLookup.SceneType);
        }

        static void Postfix(object __instance)
        {
            NetworkIdLookup.UseNonBoxingComparer(__instance);
        }
    }
}
