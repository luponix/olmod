using HarmonyLib;
using Rewired;

namespace GameMod.Hooks
{
    [HarmonyPatch(typeof(InputManager_Base), "Update")]
    class ServerCleanup_InputManager_Base_Update
    {
        static bool Prefix()
        {
            return ServerCleanup.HasLocalUser();
        }
    }
}
