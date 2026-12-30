using System.Linq;
using Overload;
using UnityEngine;

namespace GameMod.Bots
{
    static class InputStats
    {
        const float WINDOW = 30f;
        public const int MIN_HUMANS = 4;

        class Counts
        {
            public int Starved;
            public int Skipped;
            public int CaughtUp;
        }

        static Counts bots = new Counts();
        static Counts humans = new Counts();
        static float windowEnd;

        public static bool IsBot(Player player)
        {
            return player.connectionToClient != null && Hosting.IsBot(player.connectionToClient.connectionId);
        }

        static Counts For(Player player)
        {
            return IsBot(player) ? bots : humans;
        }

        public static void Missed(Player player)
        {
            if (!Hosting.HasBots || player == null)
                return;
            if (player.m_InputToProcessOnServer.Count > 0)
                For(player).Skipped++;
            else
                For(player).Starved++;
        }

        public static void CaughtUp(Player player)
        {
            if (Hosting.HasBots && player != null)
                For(player).CaughtUp++;
        }

        public static void Report()
        {
            if (Time.unscaledTime < windowEnd)
                return;
            windowEnd = Time.unscaledTime + WINDOW;
            Write("all bots", bots);
            if (Overload.NetworkManager.m_Players.Count(p => p.m_server_tick >= 0 && !IsBot(p)) >= MIN_HUMANS)
                Write("all humans", humans);
            bots = new Counts();
            humans = new Counts();
        }

        static void Write(string group, Counts sum)
        {
            if (sum.Starved + sum.Skipped + sum.CaughtUp > 0)
                Debug.LogFormat("[Bots] input {0:0} s: {1} starved {2}, skipped {3}, caught up {4}",
                    WINDOW, group, sum.Starved, sum.Skipped, sum.CaughtUp);
        }
    }
}
