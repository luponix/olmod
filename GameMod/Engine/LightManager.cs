using HarmonyLib;
using Overload;

namespace GameMod.Hooks
{
    [HarmonyPatch(typeof(LightManager), "CreateLightFlash")]
    class LightManager_CreateLightFlash
    {
        static bool Prefix()
        {
            return !GameplayManager.IsDedicatedServer();
        }
    }
}
