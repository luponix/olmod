using System;
using Overload;
using UnityEngine;
using UnityEngine.Networking;

namespace GameMod
{
    static class PreTickRead
    {
        const int MAX_LOGGED_ERRORS = 20;

        public static readonly bool Enabled;
        public static bool Reading { get; private set; }

        static readonly Func<NetworkServer> currentServer;
        static readonly Func<NetworkServer, NetworkServerSimple> transportOf;
        static int loggedErrors;

        static PreTickRead()
        {
            if (Core.GameMod.FindArg("-no-pretick-read"))
                return;
            try
            {
                currentServer = Core.EngineAccess.StaticGetter<NetworkServer>(typeof(NetworkServer), "s_Instance");
                transportOf = Core.EngineAccess.Getter<NetworkServer, NetworkServerSimple>("m_SimpleServerSimple");
                Enabled = true;
            }
            catch (MissingFieldException ex)
            {
                Debug.LogFormat("[PreTickRead] off, a network field is missing: {0}", ex.Message);
            }
        }

        public static void Read()
        {
            if (!Enabled || !GameplayManager.IsDedicatedServer() || NetworkMatch.GetMatchState() != MatchState.PLAYING)
                return;
            NetworkServer server = currentServer();
            if (server == null)
                return;
            Reading = true;
            try
            {
                transportOf(server).Update();
            }
            catch (Exception ex)
            {
                if (loggedErrors++ < MAX_LOGGED_ERRORS)
                    Debug.LogFormat("[PreTickRead] a message handler failed, the tick continues: {0}", ex);
            }
            finally
            {
                Reading = false;
            }
        }
    }
}
