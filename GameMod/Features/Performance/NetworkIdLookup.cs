using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine.Networking;

namespace GameMod.Perf
{
    static class NetworkIdLookup
    {
        class NetworkIdComparer : IEqualityComparer<NetworkInstanceId>
        {
            public bool Equals(NetworkInstanceId a, NetworkInstanceId b) { return a == b; }
            public int GetHashCode(NetworkInstanceId id) { return id.GetHashCode(); }
        }

        public static readonly System.Type SceneType = AccessTools.TypeByName("UnityEngine.Networking.NetworkScene");
        static readonly FieldInfo localObjects = AccessTools.Field(SceneType, "m_LocalObjects");
        static readonly NetworkIdComparer comparer = new NetworkIdComparer();

        public static void UseNonBoxingComparer(object scene)
        {
            var objects = (Dictionary<NetworkInstanceId, NetworkIdentity>)localObjects.GetValue(scene);
            localObjects.SetValue(scene, new Dictionary<NetworkInstanceId, NetworkIdentity>(objects, comparer));
        }
    }
}
