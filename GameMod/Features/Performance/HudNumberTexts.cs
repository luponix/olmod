using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace GameMod.Perf
{
    static class HudNumberTexts
    {
        static readonly string[] fpsTexts = new string[2048];
        static readonly string[] pingTexts = new string[2048];

        public static string Fps(int fps)
        {
            return Cached(fpsTexts, fps, "FPS: ", "");
        }

        public static string Ping(int milliseconds)
        {
            return Cached(pingTexts, milliseconds, "", " ms");
        }

        static string Cached(string[] texts, int value, string prefix, string suffix)
        {
            if (value < 0 || value >= texts.Length)
                return prefix + value + suffix;
            return texts[value] ?? (texts[value] = prefix + value + suffix);
        }

        public static IEnumerable<CodeInstruction> CachePingText(IEnumerable<CodeInstruction> instructions)
        {
            var codes = new List<CodeInstruction>(instructions);
            for (int i = 0; i + 2 < codes.Count; i++)
            {
                if (codes[i].opcode == OpCodes.Box && (Type)codes[i].operand == typeof(int) &&
                    codes[i + 1].opcode == OpCodes.Ldstr && (string)codes[i + 1].operand == " ms" &&
                    codes[i + 2].opcode == OpCodes.Call && IsConcat(codes[i + 2]))
                {
                    codes[i] = new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(HudNumberTexts), "Ping")) { labels = codes[i].labels };
                    codes.RemoveRange(i + 1, 2);
                    return codes;
                }
            }
            Debug.LogError("[Perf] UIElement.DrawPing left unchanged: ping text pattern not found");
            return codes;
        }

        static bool IsConcat(CodeInstruction code)
        {
            var method = code.operand as MethodInfo;
            return method != null && method.DeclaringType == typeof(string) && method.Name == "Concat";
        }
    }
}
