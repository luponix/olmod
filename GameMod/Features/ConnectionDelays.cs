using UnityEngine.Networking;

namespace GameMod
{
    internal static class ConnectionDelays
    {
        internal static void Shorten(ConnectionConfig config)
        {
            config.SendDelay = 0;
            config.AckDelay = 15;
        }
    }
}
