using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using System.Text;
using HarmonyLib;
using Overload;
using UnityEngine;
using UnityEngine.Networking;

namespace GameMod {

    public class MPDeathReview {
        public static bool mms_sticky_death_summary = false;

        public static DeathReviewMessage lastDeathReview;
        public static bool showDeathReviewDetails = false;
        public static bool stickyDeathReview = false;

        internal static void OnInitBeforeEachMatch() {
            MPDeathReview.lastDeathReview = null;
        }

        internal static void OnRegisterHandlers() {
            if (Client.GetClient() == null)
                return;

            Client.GetClient().RegisterHandler(MessageTypes.MsgDeathReview, OnDeathReview);
            Client.GetClient().RegisterHandler(MessageTypes.MsgSendDamage, MPObserverDamage.OnSendDamage);
        }

        private static void OnDeathReview(NetworkMessage rawMsg) {
            DeathReviewMessage rs = rawMsg.ReadMessage<DeathReviewMessage>();
            MPDeathReview.lastDeathReview = rs;
        }

        // Latch on to mini scoreboard to avoid alpha alteration through death overlay
        internal static void OnDrawMpMiniScoreboard(UIElement __instance) {
            if (MPDeathReview.lastDeathReview == null | MPInstareap.IsActive)
                return;

            if (MPDeathReview.stickyDeathReview) {
                if (GameplayManager.IsMultiplayerActive && !PlayerShip.m_typing_in_chat && Controls.JustPressed(CCInput.USE_BOOST)) {
                    MPDeathReview.showDeathReviewDetails = !MPDeathReview.showDeathReviewDetails;
                }
            } else {
                MPDeathReview.showDeathReviewDetails = GameplayManager.IsMultiplayerActive && !PlayerShip.m_typing_in_chat && Controls.IsPressed(CCInput.USE_BOOST);
            }

            if (!GameplayManager.ShowMpScoreboard)
                DrawDeathSummary(__instance);
        }

        static DeathReviewView view;

        static void DrawDeathSummary(UIElement uie) {
            if (view == null || view.review != MPDeathReview.lastDeathReview || Time.unscaledTime >= view.refreshTime)
                view = new DeathReviewView(MPDeathReview.lastDeathReview);

            Vector2 pos;
            if (MPDeathReview.stickyDeathReview) {
                pos = new Vector2(UIManager.UI_LEFT + 160f, UIManager.UI_TOP + 250f);
            } else {
                pos = new Vector2((UIManager.UI_LEFT + UIManager.UI_RIGHT) / 2f, UIManager.UI_TOP + 180f);
            }
            var killer = view.killer;
            var assister = view.assister;

            var c = UIManager.m_col_red;
            var alpha_mod = 1f;
            var w = 120f;

            if ((!MPDeathReview.stickyDeathReview || MPDeathReview.showDeathReviewDetails) && killer && killer != GameManager.m_local_player) {
                UIManager.DrawQuadBarHorizontal(pos - Vector2.down * 24f, 103f, 36f, 36f, 0.3f * UIManager.m_col_black, 199);
                c = NetworkMatch.IsTeamMode(NetworkMatch.GetMode()) ? MPTeams.TeamColor(killer.m_mp_team, 0) : UIManager.m_col_red;
                DrawHeader(uie, pos, view.killerTitle, view.killerShare, w, c, 0.35f);
                pos.y += 32f;
                DrawDamageSummary(uie, pos, c, 0.45f, alpha_mod, view.killerDamage);
                pos.y += 40f;
            }

            if (MPDeathReview.showDeathReviewDetails && assister != null && assister.netId != killer.netId) {
                UIManager.DrawQuadBarHorizontal(pos - Vector2.down * 24f, 103f, 36f, 36f, 0.3f * UIManager.m_col_black, 199);
                c = NetworkMatch.IsTeamMode(NetworkMatch.GetMode()) ? MPTeams.TeamColor(assister.m_mp_team, 0) : UIManager.m_col_white;
                DrawHeader(uie, pos, view.assisterTitle, view.assisterShare, w, c, 0.35f);
                pos.y += 32f;
                DrawDamageSummary(uie, pos, c, 0.45f, alpha_mod, view.assisterDamage);
                pos.y += 40f;
            }

            // Other enemy damage not contributed by killer/assister
            if (MPDeathReview.showDeathReviewDetails && view.hasOther) {
                UIManager.DrawQuadBarHorizontal(pos - Vector2.down * 24f, 103f, 36f, 36f, 0.3f * UIManager.m_col_black, 199);
                c = NetworkMatch.IsTeamMode(NetworkMatch.GetMode()) ? MPTeams.TeamColor(GameManager.m_local_player.m_mp_team, 0) : UIManager.m_col_white;
                DrawHeader(uie, pos, Loc.LS("OTHER"), view.otherShare, w, c, 0.35f);
                pos.y += 32f;
                DrawDamageSummary(uie, pos, c, 0.45f, alpha_mod, view.otherDamage);
                pos.y += 40f;
            }

            // Self and misc damage
            if ((MPDeathReview.showDeathReviewDetails || killer == GameManager.m_local_player && !MPDeathReview.stickyDeathReview) && view.hasSelf) {
                UIManager.DrawQuadBarHorizontal(pos - Vector2.down * 24f, 103f, 36f, 36f, 0.3f * UIManager.m_col_black, 199);
                c = NetworkMatch.IsTeamMode(NetworkMatch.GetMode()) ? MPTeams.TeamColor(GameManager.m_local_player.m_mp_team, 0) : UIManager.m_col_white;
                DrawHeader(uie, pos, Loc.LS("SELF/MISC"), view.selfShare, w, c, 0.35f);
                pos.y += 32f;
                DrawDamageSummary(uie, pos, c, 0.45f, alpha_mod, view.selfDamage);
                pos.y += 40f;
            }

            if (MPDeathReview.stickyDeathReview || (!MPDeathReview.showDeathReviewDetails && ((assister != null && assister.netId != killer.netId) || view.hasOther || (killer != GameManager.m_local_player && view.hasSelf)))) {
                if (MPDeathReview.stickyDeathReview && !MPDeathReview.showDeathReviewDetails) {
                    pos.y = 100f;
                }
                uie.DrawStringSmall(ControlPrompts.For(CCInput.USE_BOOST, Loc.LS("SHOW MORE DETAILS")), pos + Vector2.down * 18f, 0.3f, StringOffset.CENTER, UIManager.m_col_ui5 * 0.7f, alpha_mod, -1f);
            }
        }

        static void DrawHeader(UIElement uie, Vector2 pos, string s, string p, float w, Color c, float sc) {
            UIManager.DrawQuadUI(pos, w, 10f, c, 0.3f, 20); // White gradient backdrop
            uie.DrawStringSmall(s, pos + Vector2.left * 100f, sc, StringOffset.LEFT, c, 1f, w + 30f);
            uie.DrawStringSmall(p, pos + Vector2.right * 100f, sc, StringOffset.RIGHT, c, 1f);
            UIManager.DrawSpriteUI(pos - Vector2.right * (w - 6f), 0.2f, 0.2f, c, 1f, 42); // Short hyphen line left
            UIManager.DrawSpriteUI(pos + Vector2.right * (w - 6f), 0.2f, 0.2f, c, 1f, 42); // Short hyphen line right
            pos.y += 12f;
            UIManager.DrawQuadUI(pos, w, 3f, c, 1f, 22); // Bottom white line
            uie.DrawWideBox(pos, w, 1.2f, c, 1f, 4);
            pos.y -= 24f;
            UIManager.DrawQuadUI(pos, w, 3f, c, 1f, 22); // Top white line
            uie.DrawWideBox(pos, w, 1.2f, c, 1f, 4);
        }

        static void DrawDamageSummary(UIElement uie, Vector2 pos, Color c, float sc, float m_alpha, DamageGroup[] groups) {
            pos.x -= 125f;
            for (int i = 0; i < groups.Length && i < 5; i++) {
                var w = 10f + (((int)Math.Max(0f, Mathf.Log10(groups[i].damage)) + 1f) * 10f * sc);
                pos.x += w;
                uie.DrawDigitsVariable(pos, (int)Math.Max(1f, groups[i].damage), sc, StringOffset.CENTER, c, m_alpha);
                pos.x += w;
                var tex_index = GetTextureIndex(groups[i].weapon);
                if (tex_index >= 0) {
                    UIManager.DrawSpriteUI(pos, 0.3f * sc, 0.3f * sc, c, m_alpha, tex_index);
                } else {
                    uie.DrawStringSmall(">", pos, sc * 0.75f, StringOffset.CENTER, c, m_alpha);
                }

                pos.x += 10f;
                if (i + 1 < groups.Length && i + 1 < 5)
                    uie.DrawStringSmall("·", pos, sc * 1.5f, StringOffset.CENTER, c, m_alpha * 0.5f);
            }
        }

        public static int GetTextureIndex(ProjPrefab prefab) {
            switch (prefab) {
                case ProjPrefab.proj_vortex:
                    return 27;
                case ProjPrefab.proj_thunderbolt:
                    return 32;
                case ProjPrefab.proj_shotgun:
                    return 29;
                case ProjPrefab.proj_reflex:
                    return 28;
                case ProjPrefab.proj_impulse:
                    return 26;
                case ProjPrefab.proj_flak_cannon:
                    return 31;
                case ProjPrefab.proj_driller_mini:
                case ProjPrefab.proj_driller:
                    return 30;
                case ProjPrefab.proj_beam:
                    return 33;
                case ProjPrefab.missile_creeper:
                    return 107;
                case ProjPrefab.missile_devastator:
                case ProjPrefab.missile_devastator_mini:
                    return 109;
                case ProjPrefab.missile_falcon:
                    return 104;
                case ProjPrefab.missile_hunter:
                    return 106;
                case ProjPrefab.missile_pod:
                    return 105;
                case ProjPrefab.missile_smart:
                case ProjPrefab.missile_smart_mini:
                    return 108;
                case ProjPrefab.missile_timebomb:
                    return 110;
                case ProjPrefab.missile_vortex:
                    return 111;
                default:
                    return -1;
            }
        }

        // Hook in before this.CallRpcApplyDamage() call in PlayerShip.ApplyDamage() so we can truncate overkill
        internal static IEnumerable<CodeInstruction> TranspileApplyDamage(IEnumerable<CodeInstruction> codes) {
            int state = 0;
            foreach (var code in codes) {
                if (state == 0 && code.opcode == OpCodes.Call && code.operand == AccessTools.Method(typeof(GameplayManager), "AddStatsPlayerDamage"))
                    state = 1;

                if (state == 1 && code.opcode == OpCodes.Ldarg_0) {
                    state = 2;
                    yield return new CodeInstruction(OpCodes.Ldarg_0) { labels = code.labels };
                    yield return new CodeInstruction(OpCodes.Ldarg_1); //DamageInfo
                    yield return new CodeInstruction(OpCodes.Ldloc_3); // num2 float
                    yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(MPDeathReview), "AddDamageEvent"));
                    code.labels = null;
                }

                yield return code;
            }
        }

        static void AddDamageEvent(PlayerShip playerShip, DamageInfo di, float damage_scaled)
        {
            if (!Overload.NetworkManager.IsHeadless() || Postgame.IsRunning || di.damage == 0f ||
                playerShip.m_death_stats_recorded || playerShip.m_cannot_die || playerShip.c_player.m_invulnerable)
                return;

            float hitpoints = playerShip.c_player.m_hitpoints;
            var weapon = di.weapon;
            switch (weapon)
            {
                case ProjPrefab.missile_devastator_mini:
                    weapon = ProjPrefab.missile_devastator;
                    break;
                case ProjPrefab.missile_smart_mini:
                    weapon = ProjPrefab.missile_smart;
                    break;
            }

            var de = new DamageEvent
            {
                attacker = di.owner?.GetComponent<Player>(),
                weapon = weapon,
                damage = (hitpoints - damage_scaled <= 0f) ? hitpoints : damage_scaled
            };
            ServerDamageLog.AddDamage(playerShip.c_player.netId, de);

            if (MPObserver.DamageNumbersEnabled)
            {
                if (di.owner != null)
                {
                    Player attacker = di.owner.GetComponent<Player>();

                    if (attacker != null)
                    {
                        if (MPTweaks.ClientHasTweak(attacker.connectionToClient.connectionId, "damagenumbers"))
                        {
                            NetworkServer.SendToClient(attacker.connectionToClient.connectionId, MessageTypes.MsgSendDamage, new SendDamageMessage
                            {
                                m_attacker_id = attacker.netId,
                                m_defender_id = playerShip.c_player.netId,
                                m_damage = di.damage
                            });
                        }
                    }
                }
            }
        }

        internal static void ReportPlayerDeath(Player player, int num, int num2) {
            Player killer, assister = null;
            var killer_id = default(NetworkInstanceId);
            var assister_id = default(NetworkInstanceId);
            PlayerLobbyData playerLobbyData;
            if (num2 != -1 && NetworkMatch.m_players.TryGetValue(num2, out playerLobbyData)) {
                killer = Server.FindPlayerByConnectionId(playerLobbyData.m_id);
                if (killer != null)
                    killer_id = killer.netId;
            }
            if (num != -1 && NetworkMatch.m_players.TryGetValue(num, out playerLobbyData)) {
                assister = Server.FindPlayerByConnectionId(playerLobbyData.m_id);
                if (assister != null)
                    assister_id = assister.netId;
            }

            // Send stats to client and clear out
            if (MPTweaks.ClientHasTweak(player.connectionToClient.connectionId, "deathreview")) {
                NetworkServer.SendToClient(player.connectionToClient.connectionId, MessageTypes.MsgDeathReview, new DeathReviewMessage { m_killer_id = killer_id, m_assister_id = assister_id, players = ServerDamageLog.GetSummaryForDeadPlayer(player) });
            }
            ServerDamageLog.Clear(player.netId);
        }

        // Server call
        internal static void OnNetworkMatchInitBeforeEachMatch() {
            ServerDamageLog.damageEvents = new Dictionary<NetworkInstanceId, List<DamageEvent>>();
        }
    }

    static class ServerDamageLog {
        public static Dictionary<NetworkInstanceId, List<DamageEvent>> damageEvents;

        public static void AddDamage(NetworkInstanceId player_id, DamageEvent de) {
            if (!damageEvents.ContainsKey(player_id))
                damageEvents.Add(player_id, new List<DamageEvent>());

            damageEvents[player_id].Add(de);
        }

        public static void Clear(NetworkInstanceId player_id) {
            damageEvents[player_id] = new List<DamageEvent>();
        }

        public static Dictionary<NetworkInstanceId, List<DamageSummary>> GetSummaryForDeadPlayer(Player player) {
            var players = new Dictionary<NetworkInstanceId, List<DamageSummary>>();
            foreach (var dmgAttacker in damageEvents[player.netId].GroupBy(x => x.attacker == null ? player : x.attacker)) {
                players.Add(dmgAttacker.Key.netId, new List<DamageSummary>());
                foreach (var dmgStats in dmgAttacker.Select(x => x).GroupBy(x => x.weapon)) {
                    players[dmgAttacker.Key.netId].Add(new DamageSummary { weapon = dmgStats.Key, damage = dmgStats.Sum(x => x.damage) });
                }
            }

            return players;
        }
    }

    class DamageEvent {
        public Player attacker;
        public ProjPrefab weapon;
        public float damage;
    }

    public class DamageSummary {
        public ProjPrefab weapon;
        public float damage;
    }

    struct DamageGroup {
        public ProjPrefab weapon;
        public float damage;
    }

    class DeathReviewView {
        public readonly DeathReviewMessage review;
        public readonly float refreshTime;
        public readonly Player killer;
        public readonly Player assister;
        public readonly string killerTitle, killerShare, assisterTitle, assisterShare, otherShare, selfShare;
        public readonly DamageGroup[] killerDamage, assisterDamage, otherDamage, selfDamage;
        public readonly bool hasOther, hasSelf;

        public DeathReviewView(DeathReviewMessage review) {
            this.review = review;
            var players = Overload.NetworkManager.m_Players;
            var local = GameManager.m_local_player;
            refreshTime = Time.unscaledTime + 0.5f;
            killer = players.FirstOrDefault(x => x.netId == review.m_killer_id);
            assister = players.FirstOrDefault(x => x.netId == review.m_assister_id);
            float total = review.players.SelectMany(x => x.Value).Sum(x => x.damage);

            if (killer != null) {
                var damages = DamageOf(killer.netId);
                killerTitle = string.Format(Loc.LS("KILLER: {0}"), killer.m_mp_name);
                killerShare = Share(damages, total);
                killerDamage = Group(damages);
            }
            if (assister != null) {
                var damages = DamageOf(assister.netId);
                assisterTitle = string.Format(Loc.LS("ASSIST: {0}"), assister.m_mp_name);
                assisterShare = Share(damages, total);
                assisterDamage = Group(damages);
            }

            var otherIds = players.Where(x => x.netId != local.netId && x != killer && x != assister && (x.m_mp_team == MpTeam.ANARCHY || x.m_mp_team != local.m_mp_team)).Select(x => x.netId).ToList();
            hasOther = review.players.Any(x => otherIds.Contains(x.Key));
            var otherDamages = review.players.Where(x => otherIds.Contains(x.Key)).SelectMany(x => x.Value).ToList();
            otherShare = Share(otherDamages, total);
            otherDamage = Group(otherDamages);

            var selfIds = players.Where(x => x.netId == local.netId || (NetworkMatch.GetMode() == MatchMode.TEAM_ANARCHY && x.m_mp_team == local.m_mp_team)).Select(x => x.netId).ToList();
            hasSelf = review.players.Any(x => selfIds.Contains(x.Key));
            var selfDamages = review.players.Where(x => selfIds.Contains(x.Key)).SelectMany(x => x.Value).ToList();
            selfShare = Share(selfDamages, total);
            selfDamage = Group(selfDamages);
        }

        List<DamageSummary> DamageOf(NetworkInstanceId id) {
            List<DamageSummary> damages;
            return review.players.TryGetValue(id, out damages) ? damages : new List<DamageSummary>();
        }

        static string Share(List<DamageSummary> damages, float total) {
            return $"[{(damages.Sum(x => x.damage) / total):P0}]";
        }

        static DamageGroup[] Group(List<DamageSummary> damages) {
            return damages.GroupBy(x => x.weapon)
                .Select(g => new DamageGroup { weapon = g.Key, damage = g.Sum(y => y.damage) })
                .OrderByDescending(g => g.damage)
                .ToArray();
        }
    }

    public class DeathReviewMessage : MessageBase {
        public override void Serialize(NetworkWriter writer) {
            writer.Write((byte)0); // version
            writer.Write(m_killer_id); // Killer
            writer.Write(m_assister_id); // Assister
            writer.WritePackedUInt32((uint)players.Count);
            foreach (var player in players) {
                writer.Write(player.Key);
                writer.WritePackedUInt32((uint)player.Value.Count);
                foreach (var damageType in player.Value) {
                    writer.WritePackedUInt32((uint)damageType.weapon);
                    writer.Write(damageType.damage);
                }
            }
        }

        public override void Deserialize(NetworkReader reader) {
            players = new Dictionary<NetworkInstanceId, List<DamageSummary>>();
            var version = reader.ReadByte();
            m_killer_id = reader.ReadNetworkId();
            m_assister_id = reader.ReadNetworkId();
            var numPlayers = reader.ReadPackedUInt32();
            for (int i = 0; i < numPlayers; i++) {
                NetworkInstanceId m_player_id = reader.ReadNetworkId();
                players.Add(m_player_id, new List<DamageSummary>());
                uint damageCount = reader.ReadPackedUInt32();
                for (int j = 0; j < damageCount; j++) {
                    ProjPrefab weapon = (ProjPrefab)reader.ReadPackedUInt32();
                    float damage = reader.ReadSingle();
                    players[m_player_id].Add(new DamageSummary { weapon = weapon, damage = damage });
                }
            }
        }

        public Dictionary<NetworkInstanceId, List<DamageSummary>> players;
        public NetworkInstanceId m_killer_id;
        public NetworkInstanceId m_assister_id;
    }

    static class MPDeathReview_PatchShowMpScoreboard {
        internal static bool PatchShowMpScoreboard(bool ShowMpScoreboard) {
            return ShowMpScoreboard || (GameManager.m_local_player.m_hitpoints <= 0f && MPDeathReview.showDeathReviewDetails && !MPDeathReview.stickyDeathReview);
        }

        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> codes) {
            foreach (var code in codes) {
                if (code.opcode == OpCodes.Ldsfld && code.operand == AccessTools.Field(typeof(GameplayManager), "ShowMpScoreboard")) {
                    yield return code;
                    yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(MPDeathReview_PatchShowMpScoreboard), "PatchShowMpScoreboard"));

                    continue;
                }

                yield return code;
            }
        }
    }
}
