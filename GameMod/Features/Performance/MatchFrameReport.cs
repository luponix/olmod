using System;
using System.Globalization;
using System.Text;
using GameMod.VersionHandling;
using Overload;
using UnityEngine;

namespace GameMod.Perf
{
    static class MatchFrameReport
    {
        const int WorstHitches = 5;
        const float HitchFactor = 2f;
        const float HitchExtraMs = 4f;
        const string Separator = "----------------------------------------------------------------------------------------------------";

        class Timings
        {
            const int Bins = 5000;
            const float BinMs = 0.02f;

            readonly int[] bins = new int[Bins];
            readonly double[] minuteSums = new double[3];
            readonly int[] minuteCounts = new int[3];
            double sum;
            float max;
            public int Count { get; private set; }

            public void Clear()
            {
                Array.Clear(bins, 0, Bins);
                Array.Clear(minuteSums, 0, minuteSums.Length);
                Array.Clear(minuteCounts, 0, minuteCounts.Length);
                sum = 0;
                max = 0;
                Count = 0;
            }

            public void Add(float ms, bool isFirstMinute)
            {
                bins[Mathf.Clamp((int)(ms / BinMs), 0, Bins - 1)]++;
                sum += ms;
                max = Math.Max(max, ms);
                Count++;
                int minute = isFirstMinute ? 0 : 2;
                minuteSums[minute] += ms;
                minuteCounts[minute]++;
            }

            public void EndMinute()
            {
                minuteSums[1] = minuteSums[2];
                minuteCounts[1] = minuteCounts[2];
                minuteSums[2] = 0;
                minuteCounts[2] = 0;
            }

            public void Write(StringBuilder text, string label)
            {
                text.AppendFormat("    {0,-26}{1,9}{2,9}{3,9}{4,9}{5,9}{6,12}{7,12}\n", label,
                    Text(Percentile(0.5)), Text(Percentile(0.99)), Text(Percentile(0.999)), Text(max),
                    Text(Average(sum, Count)), Text(Average(minuteSums[0], minuteCounts[0])), Text(Average(minuteSums[1], minuteCounts[1])));
            }

            string Text(double ms)
            {
                return Count == 0 || ms < 0 ? "-" : ms.ToString("F2", CultureInfo.InvariantCulture);
            }

            static double Average(double total, int count)
            {
                return count == 0 ? -1 : total / count;
            }

            double Percentile(double fraction)
            {
                int remaining = (int)(fraction * Count);
                for (int i = 0; i < Bins - 1; i++)
                {
                    remaining -= bins[i];
                    if (remaining < 0)
                        return Math.Min(max, (i + 0.5) * BinMs);
                }
                return max;
            }
        }

        enum Cause { CollectionWhileDead, Collection, LateWakeUp, Busy, Waiting, Unknown, Count }

        static readonly string[] causeTexts =
        {
            "garbage collection while dead", "garbage collection", "late wake-up from the frame limiter",
            "main thread busy", "main thread waited (GPU, driver, disk or system)", "not known"
        };

        struct Hitch
        {
            public float Seconds;
            public float Ms;
            public float WorkMs;
            public int Steps;
            public Cause Cause;
        }

        static readonly Timings frameTimes = new Timings();
        static readonly Timings workWithStep = new Timings();
        static readonly Timings workWithoutStep = new Timings();
        static readonly int[] hitchCounts = new int[(int)Cause.Count];
        static readonly Hitch[] worst = new Hitch[WorstHitches];

        static bool recording;
        static string level;
        static int mostPlayers;
        static int minutes;
        static double seconds;
        static double unfocusedSeconds;
        static float recentMs;
        static int hitches;
        static int collections;
        static long allocatedBytes;
        static long firstHeapBytes;
        static long lastHeapBytes;

        public static void Add(float frameMs, float workMs, int steps, long heapBytes, long heapGrowth, float mainThreadRunMs)
        {
            MatchState state = NetworkMatch.GetMatchState();
            if (state != MatchState.PLAYING)
            {
                if (recording && state != MatchState.POSTGAME)
                {
                    recording = false;
                    if (seconds >= 1)
                        Debug.Log(Text());
                }
                return;
            }
            if (!recording)
            {
                Begin(frameMs, heapBytes);
                return;
            }

            lastHeapBytes = heapBytes;
            if (heapGrowth < 0)
                collections++;
            else
                allocatedBytes += heapGrowth;
            mostPlayers = Math.Max(mostPlayers, NetworkMatch.m_players.Count);
            if (!Application.isFocused)
            {
                unfocusedSeconds += frameMs / 1000.0;
                return;
            }

            seconds += frameMs / 1000.0;
            if (seconds >= (minutes + 1) * 60)
            {
                minutes++;
                frameTimes.EndMinute();
                workWithStep.EndMinute();
                workWithoutStep.EndMinute();
            }
            frameTimes.Add(frameMs, minutes == 0);
            (steps > 0 ? workWithStep : workWithoutStep).Add(workMs, minutes == 0);

            if (frameMs > recentMs * HitchFactor && frameMs > recentMs + HitchExtraMs)
                AddHitch(frameMs, workMs, steps, FindCause(frameMs, workMs, heapGrowth, mainThreadRunMs));
            recentMs += (Math.Min(frameMs, recentMs * HitchFactor) - recentMs) * 0.05f;
        }

        static void Begin(float frameMs, long heapBytes)
        {
            recording = true;
            frameTimes.Clear();
            workWithStep.Clear();
            workWithoutStep.Clear();
            Array.Clear(hitchCounts, 0, hitchCounts.Length);
            Array.Clear(worst, 0, worst.Length);
            level = GameplayManager.Level != null ? GameplayManager.Level.DisplayName : "unknown level";
            mostPlayers = minutes = hitches = collections = 0;
            seconds = unfocusedSeconds = 0;
            allocatedBytes = 0;
            recentMs = frameMs;
            firstHeapBytes = lastHeapBytes = heapBytes;
        }

        static Cause FindCause(float frameMs, float workMs, long heapGrowth, float mainThreadRunMs)
        {
            if (heapGrowth < 0)
            {
                Player player = GameManager.m_local_player;
                bool isDead = player != null && player.c_player_ship != null && (player.c_player_ship.m_dying || player.c_player_ship.m_dead);
                return isDead ? Cause.CollectionWhileDead : Cause.Collection;
            }
            if (workMs < frameMs / 2)
                return Cause.LateWakeUp;
            if (mainThreadRunMs <= 0)
                return Cause.Unknown;
            return mainThreadRunMs > frameMs / 2 ? Cause.Busy : Cause.Waiting;
        }

        static void AddHitch(float frameMs, float workMs, int steps, Cause cause)
        {
            hitches++;
            hitchCounts[(int)cause]++;
            int place = WorstHitches;
            while (place > 0 && worst[place - 1].Ms < frameMs)
                place--;
            if (place == WorstHitches)
                return;
            Array.Copy(worst, place, worst, place + 1, WorstHitches - place - 1);
            worst[place] = new Hitch { Seconds = (float)(seconds + unfocusedSeconds), Ms = frameMs, WorkMs = workMs, Steps = steps, Cause = cause };
        }

        static string Text()
        {
            var text = new StringBuilder("\n" + Separator + "\n\n");
            double totalSeconds = seconds + unfocusedSeconds;
            text.AppendFormat("[Performance] {0}, {1}, {2}, {3} players\n\n", OlmodVersion.FullVersionString, level,
                NetworkMatch.GetModeString(NetworkMatch.GetMode()), mostPlayers);
            WriteRow(text, "duration", Clock(totalSeconds) + " min, " + frameTimes.Count + " frames");
            if (unfocusedSeconds >= 1)
                WriteRow(text, "not counted", Clock(unfocusedSeconds) + " min without window focus");
            WriteRow(text, "frame limit", FramePacer.LimitText() + (FramePacer.WaitIsInWork ? " (work includes the wait)" : ""));
            WriteRow(text, "garbage", string.Format(CultureInfo.InvariantCulture, "{0:F2} MB/s, {1} collections, heap {2} -> {3} MB",
                allocatedBytes / 1048576.0 / Math.Max(1, totalSeconds), collections, firstHeapBytes >> 20, lastHeapBytes >> 20));

            text.AppendFormat("\n    {0,-26}{1,9}{2,9}{3,9}{4,9}{5,9}{6,12}{7,12}\n",
                "milliseconds", "p50", "p99", "p99.9", "max", "average", "first min", "last min");
            frameTimes.Write(text, "frame time");
            workWithStep.Write(text, "work, physics step");
            workWithoutStep.Write(text, "work, no physics step");

            text.Append('\n');
            WriteRow(text, "hitches", hitches.ToString());
            for (int i = 0; i < hitchCounts.Length; i++)
                if (hitchCounts[i] > 0)
                    text.AppendFormat("    {0,9}  {1}\n", hitchCounts[i], causeTexts[i]);
            if (hitches > 0)
            {
                text.AppendFormat("\n    {0,9}{1,9}{2,9}{3,9}  {4}\n", "worst at", "ms", "work", "steps", "cause");
                foreach (Hitch hitch in worst)
                    if (hitch.Ms > 0)
                        text.AppendFormat(CultureInfo.InvariantCulture, "    {0,9}{1,9:F2}{2,9:F2}{3,9}  {4}\n",
                            Clock(hitch.Seconds), hitch.Ms, hitch.WorkMs, hitch.Steps, causeTexts[(int)hitch.Cause]);
            }
            return text.Append("\n" + Separator + "\n").ToString();
        }

        static void WriteRow(StringBuilder text, string label, string value)
        {
            text.AppendFormat("    {0,-14}{1}\n", label, value);
        }

        static string Clock(double time)
        {
            return string.Format("{0}:{1:00}", (int)time / 60, (int)time % 60);
        }
    }
}
