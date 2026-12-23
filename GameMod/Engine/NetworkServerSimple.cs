using HarmonyLib;
using UnityEngine.Networking;

namespace GameMod.Hooks
{
    [HarmonyPatch(typeof(NetworkServerSimple), "UpdateConnections")]
    class NetworkServerSimple_UpdateConnections
    {
        static bool Prefix()
        {
            return !PreTickRead.Reading;
        }
    }
}
