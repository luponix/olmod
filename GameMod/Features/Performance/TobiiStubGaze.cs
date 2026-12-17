using System;
using HarmonyLib;
using Overload;
using Tobii.Gaming;
using UnityEngine;

namespace GameMod.Perf
{
    static class TobiiStubGaze
    {
        public static bool HostIsStub()
        {
            if (Application.platform == RuntimePlatform.WindowsPlayer)
                return false;
            Type host = AccessTools.TypeByName("Tobii.Gaming.Internal.TobiiHost");
            Type stub = AccessTools.TypeByName("Tobii.Gaming.Stubs.TobiiHostStub");
            return stub != null && (host == null || host.IsSubclassOf(stub));
        }

        public static bool SkipGazePoll()
        {
            UIManager.lastGazePoint = GazePoint.Invalid;
            return false;
        }
    }
}
