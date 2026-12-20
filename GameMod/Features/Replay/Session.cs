using Overload;
using UnityEngine;

namespace GameMod.Replay
{
    public enum SessionMode { Off, Recording, Playback }

    public static class Session
    {
        public static SessionMode Mode = SessionMode.Off;

        public static bool RecordReplays = false;

        public static void SetRecordReplays(bool on)
        {
            RecordReplays = on;
            PilotManager.SavePreferences();
        }

        public static string RosterName(string rosterName, int rosterIndex, string nameFromEvent = null)
        {
            // a challenge records the raw pilot name; multiplayer names arrive upper case (Client.cs:338)
            if (!string.IsNullOrEmpty(rosterName))
                return rosterName.ToUpperInvariant();
            if (!string.IsNullOrEmpty(nameFromEvent))
                return nameFromEvent.ToUpperInvariant();
            return rosterIndex >= 0 ? string.Format(Loc.LS("PLAYER {0}"), rosterIndex + 1) : "?";
        }

        public static string ModeName(int matchMode)
        {
            if (matchMode == Recording.CHALLENGE_MATCH_MODE)
                return Loc.LS("CHALLENGE");
            if (matchMode == (int)MPInstareap.LEGACY_MATCH_MODE)
                return Loc.LS("INSTAREAP");
            if (matchMode >= 0 && matchMode < (int)ExtMatchMode.NUM)
                return Loc.LS(ExtMatchMode.ToString((MatchMode)matchMode));
            return string.Format(Loc.LS("MODE {0}"), matchMode);
        }

        public static string FormatTime(float seconds)
        {
            int wholeSeconds = Mathf.FloorToInt(Mathf.Max(0f, seconds));
            return (wholeSeconds / 60).ToString("0") + ":" + (wholeSeconds % 60).ToString("00");
        }

        public static string FormatTimeTenths(float seconds)
        {
            int tenths = Mathf.FloorToInt(Mathf.Max(0f, seconds) * 10f);
            return (tenths / 600).ToString("0") + ":" + (tenths / 10 % 60).ToString("00") +
                   "." + (tenths % 10).ToString();
        }

        internal static void CreateNewGamePrefix()
        {
            if (Playback.Launching)
                return;

            Recorder.OnNewGame();
            Playback.Stop();
        }
    }
}
