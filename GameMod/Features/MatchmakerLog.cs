using HarmonyLib;
using Overload;
using System.Collections.Generic;
using UnityEngine;

namespace GameMod
{
    static class MatchmakerLog
    {
        // Disable UIManager update for headless server, fixes Tobii log spam
        internal static bool ShouldUpdateUIManager()
        {
            return !GameplayManager.IsDedicatedServer();
        }

        // remove newlines from LocalLANHost Log messages to prevent many-line matchmaker json dumps
        internal static void FlattenLogMessage(ref string message, ref object[] args)
        {
            if (args != null && args.Length > 0)
            {
                message = string.Format(message, args).Replace("\r\n", " ").Replace("\n", " ");
                args = null;
            }
        }

        // Log analytics event
        internal static void LogAnalyticsEvent(string customEventName, IDictionary<string, object> eventData)
        {
            Debug.Log("[Matchmaker] AnalyticsCustomEvent " + customEventName + " " + eventData.Join());
        }
    }
}
