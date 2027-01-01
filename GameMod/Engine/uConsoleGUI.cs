using HarmonyLib;
using Overload;
using GameMod.Perf;

namespace GameMod.Hooks
{
    [HarmonyPatch(typeof(uConsoleGUI), "RefreshLogText")]
    class uConsoleGUI_RefreshLogText
    {
        static bool Prefix()
        {
            return ConsoleLogText.CanRefresh();
        }
    }

    [HarmonyPatch(typeof(uConsoleGUI), "Update")]
    class ServerCleanup_uConsoleGUI_Update
    {
        static bool Prefix()
        {
            return !GameplayManager.IsDedicatedServer();
        }
    }

    [HarmonyPatch(typeof(uConsoleGUI), "Update")]
    class uConsoleGUI_Update
    {
        static void Postfix(uConsoleGUI __instance)
        {
            ConsoleLogText.RefreshWhenOpened(__instance);
        }
    }
}
