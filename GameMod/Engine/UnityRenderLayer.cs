using HarmonyLib;

namespace GameMod.Hooks
{
    [HarmonyPatch(typeof(UnityRenderLayer), "DrawFinal")]
    class ServerCleanup_UnityRenderLayer_DrawFinal
    {
        static bool Prefix()
        {
            return ServerCleanup.UploadsUIMesh();
        }
    }
}
