using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Overload;
using UnityEngine;

namespace GameMod.Perf
{
    static class BroadcastStateCollections
    {
        static IList receivedPackets;
        static readonly HashSet<IPEndPointProcessId> disconnected = new HashSet<IPEndPointProcessId>();

        public static IEnumerable<CodeInstruction> RemoveTickAllocations(IEnumerable<CodeInstruction> instructions)
        {
            var original = new List<CodeInstruction>(instructions);
            var codes = new List<CodeInstruction>(original);
            int collections = ReuseCollections(codes);
            int disposals = DisposeEnumeratorsDirectly(codes);
            if (collections == 2 && disposals == 3)
                return codes;
            Debug.LogError("[Perf] BroadcastState.Tick left unchanged: expected 2 collection allocations and 3 enumerator disposals, found " + collections + " and " + disposals);
            return original;
        }

        static int ReuseCollections(List<CodeInstruction> codes)
        {
            int replaced = 0;
            for (int i = 0; i < codes.Count; i++)
            {
                var constructor = codes[i].operand as ConstructorInfo;
                if (codes[i].opcode != OpCodes.Newobj || constructor == null || constructor.GetParameters().Length != 0)
                    continue;
                Type type = constructor.DeclaringType;
                if (type == typeof(HashSet<IPEndPointProcessId>))
                {
                    codes[i] = new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(BroadcastStateCollections), "ClearedDisconnected")) { labels = codes[i].labels };
                    replaced++;
                }
                else if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>))
                {
                    receivedPackets = (IList)Activator.CreateInstance(type);
                    codes[i] = new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(BroadcastStateCollections), "ClearedReceivedPackets")) { labels = codes[i].labels };
                    codes.Insert(i + 1, new CodeInstruction(OpCodes.Castclass, type));
                    replaced++;
                }
            }
            return replaced;
        }

        static int DisposeEnumeratorsDirectly(List<CodeInstruction> codes)
        {
            int replaced = 0;
            for (int i = 0; i + 1 < codes.Count; i++)
            {
                var enumerator = codes[i].operand as Type;
                var called = codes[i + 1].operand as MethodInfo;
                if (codes[i].opcode != OpCodes.Constrained || enumerator == null || !enumerator.IsValueType || called == null || called.Name != "Dispose")
                    continue;
                codes[i + 1] = new CodeInstruction(OpCodes.Call, enumerator.GetMethod("Dispose", Type.EmptyTypes)) { labels = codes[i].labels.Concat(codes[i + 1].labels).ToList() };
                codes.RemoveAt(i);
                replaced++;
            }
            return replaced;
        }

        static object ClearedReceivedPackets()
        {
            receivedPackets.Clear();
            return receivedPackets;
        }

        static HashSet<IPEndPointProcessId> ClearedDisconnected()
        {
            disconnected.Clear();
            return disconnected;
        }
    }
}
