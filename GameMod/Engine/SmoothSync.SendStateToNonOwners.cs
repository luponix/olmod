using System.Collections.ObjectModel;
using GameMod.Core;
using Smooth;
using UnityEngine.Networking;

namespace GameMod.Overrides
{
    static class SmoothSyncOverride
    {
        static readonly SharedMessage sharedState = new SharedMessage();

        public static void SendStateToNonOwners(SmoothSync sync, NetworkIdentity identity, MessageBase state)
        {
            ReadOnlyCollection<NetworkConnection> observers = identity.observers;
            sharedState.Reset();
            for (int i = 0; i < NetworkServer.connections.Count; i++)
            {
                NetworkConnection conn = NetworkServer.connections[i];
                if (conn == null || conn == identity.clientAuthorityOwner || conn.hostId == -1 || !conn.isReady || !conn.isConnected || !observers.Contains(conn))
                {
                    continue;
                }
                if (sharedState.NeedsWrite)
                {
                    sharedState.Write(Smooth.MsgType.SmoothSyncFromServerToNonOwners, state);
                }
                sharedState.Send(conn, sync.networkChannel);
            }
        }
    }
}
