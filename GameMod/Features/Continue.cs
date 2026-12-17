using System.Reflection;
using HarmonyLib;
using Overload;
using UnityEngine;

namespace GameMod {
    static class MPContinue
    {
        private static readonly System.Action<UIElement, Vector2> drawMpScoreboardRaw =
            (System.Action<UIElement, Vector2>)System.Delegate.CreateDelegate(typeof(System.Action<UIElement, Vector2>),
                typeof(UIElement).GetMethod("DrawMpScoreboardRaw", BindingFlags.NonPublic | BindingFlags.Instance));

        private static string subHeader;
        private static string subHeaderMode;
        private static string subHeaderLevel;

        internal static bool DrawPostMatchScoreboard(UIElement __instance)
        {
            if (!MenuManager.m_mp_lan_match)
                return true;
            var uie = __instance;
            uie.DrawMenuBG();
            Vector2 position = uie.m_position;
            position.y = UIManager.UI_TOP + 75f;
            uie.DrawHeaderLarge(position, Loc.LS("SCOREBOARD"));
            position.y += 42f;
            MatchMode mode = NetworkMatch.GetMode();
            string modeName = NetworkMatch.GetModeString(mode);
            string level = GameplayManager.Level.DisplayName;
            if (subHeader == null || modeName != subHeaderMode || level != subHeaderLevel)
            {
                subHeader = modeName + " - " + level;
                subHeaderMode = modeName;
                subHeaderLevel = level;
            }
            uie.DrawSubHeader(subHeader, position);
            position.y += 20f;
            uie.DrawMenuSeparator(position);
            position.y += 20f;
            position.x = 0f;
            position.y += 10f;
            drawMpScoreboardRaw(uie, position);
            position.y = UIManager.UI_BOTTOM - 30f;
            uie.SelectAndDrawItem(Loc.LS("MULTIPLAYER MENU"), position, 100, false);
            position.y -= 62f;
            uie.SelectAndDrawItem(Loc.LS(NetworkMatch.m_match_req_password == "" ? "CREATE AGAIN" : "JOIN AGAIN"), position, 2, false);
            return false;
        }

        internal static void HandleContinueSelection()
        {
            if (MenuManager.m_menu_sub_state != MenuSubState.ACTIVE || NetworkManager.IsHeadless() || !UIManager.PushedSelect(100) ||
                UIManager.m_menu_selection != 2)
                return;
            MenuManager.PlaySelectSound();
            UIManager.DestroyAll();

            NetworkMatch.SetNetworkGameClientMode(NetworkMatch.NetworkGameClientMode.Invalid);
            NetworkMatch.SetNetworkGameClientMode(NetworkMatch.NetworkGameClientMode.LocalLAN);
            MenuManager.ClearMpStatus();

            if (NetworkMatch.m_match_req_password == "")
            {
                MenuManager.ChangeMenuState(MenuState.MP_LOCAL_MATCH);
            }
            else
            {
                MenuManager.m_mp_status = Loc.LS("JOINING " + MPInternet.ClientModeName());
                NetworkMatch.JoinPrivateLobby(MPInternet.MenuPassword);
            }
        }
    }
}
