using HarmonyLib;
using Overload;
using Rewired;

namespace GameMod.Hooks
{
    [HarmonyPatch(typeof(InputManager_Base), "Update")]
    class ServerCleanup_InputManager_Base_Update
    {
        static bool Prefix()
        {
            return !GameplayManager.IsDedicatedServer();
        }
    }

    [HarmonyPatch(typeof(InputManager_Base), "Update")]
    class TickInput_InputManager_Base_Update
    {
        static bool Prefix(InputManager_Base __instance)
        {
            return TickInput.ShouldPollJoysticks(__instance);
        }
    }
}
