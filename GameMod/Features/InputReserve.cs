using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GameMod.Bots;
using Overload;
using UnityEngine;

namespace GameMod
{
    static class InputReserve
    {
        const int BUCKETS = 5;

        class Counts
        {
            public int Ticks;
            public readonly int[] Reserve = new int[BUCKETS];
            public readonly int[] Depth = new int[BUCKETS];
            public int Starved;
            public int StarvedAfterRespawn;
            public int Skipped;
            public int CaughtUp;
            public int LongestStarved;
        }

        class Connection
        {
            public bool IsBot;
            public bool IsAlive;
            public bool AwaitsInputAfterRespawn;
            public int StarvedInRow;
            public readonly int[] NewestInputAtTickStart = { -1, -1, -1, -1, -1 };
            public readonly Counts Counts = new Counts();
        }

        static readonly Dictionary<Player, Connection> connections = new Dictionary<Player, Connection>();
        static int mostHumans;
        static int ticks;
        static int extraTicksInFrame;
        static int lastTickFrame;
        static float firstTickTime;
        static float lastTickTime;

        public static void MarkTickStart()
        {
            if (!GameplayManager.IsDedicatedServer())
                return;
            if (NetworkMatch.GetMatchState() != MatchState.PLAYING)
            {
                if (connections.Count > 0)
                    WriteMatch();
                connections.Clear();
                mostHumans = ticks = extraTicksInFrame = 0;
                return;
            }

            lastTickTime = Time.realtimeSinceStartup;
            if (ticks == 0)
                firstTickTime = lastTickTime;
            else if (Time.frameCount == lastTickFrame)
                extraTicksInFrame++;
            lastTickFrame = Time.frameCount;
            ticks++;

            int humans = 0;
            foreach (Player player in Overload.NetworkManager.m_Players)
            {
                if (player == null || player.m_spectator || player.m_server_tick < 0)
                    continue;
                Connection connection;
                if (!connections.TryGetValue(player, out connection))
                    connections[player] = connection = new Connection { IsBot = InputStats.IsBot(player) };

                int[] newest = connection.NewestInputAtTickStart;
                Array.Copy(newest, 0, newest, 1, BUCKETS - 1);
                newest[0] = player.m_server_tick;

                connection.IsAlive = !player.c_player_ship.m_dead && !player.c_player_ship.m_dying;
                if (connection.IsAlive)
                {
                    connection.Counts.Ticks++;
                    connection.Counts.Depth[Math.Min(player.m_InputToProcessOnServer.Count, BUCKETS - 1)]++;
                }
                else
                {
                    connection.AwaitsInputAfterRespawn = true;
                    connection.StarvedInRow = 0;
                }
                if (!connection.IsBot && connection.Counts.Ticks > 0)
                    humans++;
            }
            mostHumans = Math.Max(mostHumans, humans);
        }

        public static void Used(Player player, int inputTick)
        {
            Connection connection;
            if (!connections.TryGetValue(player, out connection))
                return;
            connection.AwaitsInputAfterRespawn = false;
            connection.StarvedInRow = 0;
            if (!connection.IsAlive)
                return;
            int reserve = 0;
            while (reserve < BUCKETS - 1 && inputTick <= connection.NewestInputAtTickStart[reserve + 1])
                reserve++;
            connection.Counts.Reserve[reserve]++;
        }

        public static void CaughtUp(Player player)
        {
            Connection connection;
            if (connections.TryGetValue(player, out connection) && connection.IsAlive)
                connection.Counts.CaughtUp++;
        }

        public static void Missed(Player player)
        {
            Connection connection;
            if (!connections.TryGetValue(player, out connection) || !connection.IsAlive)
                return;
            Counts counts = connection.Counts;
            if (connection.AwaitsInputAfterRespawn)
            {
                counts.StarvedAfterRespawn++;
            }
            else if (player.m_InputToProcessOnServer.Count > 0)
            {
                counts.Skipped++;
                connection.StarvedInRow = 0;
            }
            else
            {
                counts.Starved++;
                counts.LongestStarved = Math.Max(counts.LongestStarved, ++connection.StarvedInRow);
            }
        }

        static void WriteMatch()
        {
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[InputReserve] match: {0} ticks, {1:0.00} ticks/s, {2} extra ticks in one frame, pre-tick read {3}",
                ticks, (ticks - 1) / (lastTickTime - firstTickTime), extraTicksInFrame, PreTickRead.Enabled ? "on" : "off"));

            List<Connection> played = connections.Values.Where(c => c.Counts.Ticks > 0).ToList();
            if (mostHumans < InputStats.MIN_HUMANS)
            {
                if (played.Count > 1)
                    WriteRow("all players", Sum(played));
                return;
            }
            List<Connection> humans = played.Where(c => !c.IsBot).ToList();
            WriteRow("all humans", Sum(humans));
            if (humans.Count < played.Count)
                WriteRow("all bots", Sum(played.Where(c => c.IsBot)));
            foreach (Connection human in humans.OrderBy(c => UnityEngine.Random.value))
                WriteRow("one human", human.Counts);
        }

        static Counts Sum(IEnumerable<Connection> group)
        {
            var sum = new Counts();
            foreach (Counts counts in group.Select(c => c.Counts))
            {
                sum.Ticks += counts.Ticks;
                for (int i = 0; i < BUCKETS; i++)
                {
                    sum.Reserve[i] += counts.Reserve[i];
                    sum.Depth[i] += counts.Depth[i];
                }
                sum.Starved += counts.Starved;
                sum.StarvedAfterRespawn += counts.StarvedAfterRespawn;
                sum.Skipped += counts.Skipped;
                sum.CaughtUp += counts.CaughtUp;
                sum.LongestStarved = Math.Max(sum.LongestStarved, counts.LongestStarved);
            }
            return sum;
        }

        static void WriteRow(string label, Counts counts)
        {
            float minutes = counts.Ticks / 3600f;
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[InputReserve] {0}: reserve 0/1/2/3/4+ ticks {1} %, queue 0/1/2/3/4+ inputs {2} %, per minute {3:0.0} starved, {4:0.0} starved after respawn, {5:0.0} skipped, {6:0.0} caught up, longest starved {7} ticks",
                label, Shares(counts.Reserve), Shares(counts.Depth), counts.Starved / minutes, counts.StarvedAfterRespawn / minutes,
                counts.Skipped / minutes, counts.CaughtUp / minutes, counts.LongestStarved));
        }

        static string Shares(int[] buckets)
        {
            float total = Math.Max(1, buckets.Sum());
            return string.Join("/", buckets.Select(b => (100f * b / total).ToString("0.00", CultureInfo.InvariantCulture)).ToArray());
        }
    }
}
