using HarmonyLib;
using Overload;

namespace GameMod.Hooks
{
    [HarmonyPatch(typeof(UnityRenderLayer), "DrawFinal")]
    class ServerCleanup_UnityRenderLayer_DrawFinal
    {
        static bool Prefix()
        {
            return !GameplayManager.IsDedicatedServer();
        }
    }
}
