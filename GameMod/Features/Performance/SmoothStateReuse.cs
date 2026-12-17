using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Smooth;
using UnityEngine;
using UnityEngine.Networking;

namespace GameMod.Perf
{
    static class SmoothStateReuse
    {
        static readonly State lerped = new State();
        static readonly NetworkState received = new NetworkState();

        public static State Lerp(State start, State end, float t)
        {
            lerped.syncPosition = true;
            lerped.syncRotation = true;
            lerped.position = Vector3.Lerp(start.position, end.position, t);
            lerped.rotation = Quaternion.Lerp(start.rotation, end.rotation, t);
            lerped.velocity = Vector3.Lerp(start.velocity, end.velocity, t);
            lerped.angularVelocity = Vector3.Lerp(start.angularVelocity, end.angularVelocity, t);
            lerped.ownerTimestamp = (int)Mathf.Lerp(start.ownerTimestamp, end.ownerTimestamp, t);
            return lerped;
        }

        static NetworkState ReadNetworkState(NetworkMessage message)
        {
            received.smoothSync = null;
            received.state = new State();
            message.ReadMessage(received);
            return received;
        }

        public static IEnumerable<CodeInstruction> ReuseReceivedNetworkState(IEnumerable<CodeInstruction> instructions)
        {
            var codes = new List<CodeInstruction>(instructions);
            int read = codes.FindIndex(code => (code.opcode == OpCodes.Call || code.opcode == OpCodes.Callvirt) && code.operand is MethodInfo &&
                                               ((MethodInfo)code.operand).Name == "ReadMessage" &&
                                               ((MethodInfo)code.operand).IsGenericMethod &&
                                               ((MethodInfo)code.operand).GetGenericArguments()[0] == typeof(NetworkState));
            if (read < 0)
            {
                Debug.LogError("[Perf] SmoothSync.HandleSyncFromServerToNonOwners left unchanged: ReadMessage<NetworkState> not found");
                return codes;
            }
            codes[read] = new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(SmoothStateReuse), "ReadNetworkState")) { labels = codes[read].labels };
            return codes;
        }
    }
}
