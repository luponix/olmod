using System.Reflection;
using HarmonyLib;
using Overload;
using UnityEngine.Networking;

namespace GameMod
{
    internal static class Postgame
    {
        internal const string CLIENT_TWEAK = "postgamedeath";
        private static readonly FieldInfo hitpointsLastSent = AccessTools.Field(typeof(Player), "m_hitpoints_last_sent");

        internal struct DamageWindow
        {
            internal bool isOpen;
            internal NetworkConnection uninformedVictim;
        }

        internal static bool IsRunning
        {
            get { return NetworkMatch.GetMatchState() == MatchState.POSTGAME; }
        }

        internal static DamageWindow OpenDamageWindow(PlayerShip ship)
        {
            var window = new DamageWindow();
            if (!Overload.NetworkManager.IsServer() || !NetworkMatch.m_postgame || !IsRunning)
                return window;
            NetworkMatch.m_postgame = false;
            window.isOpen = true;
            NetworkConnection victim = ship.connectionToClient;
            if (victim != null && victim.isReady && !MPTweaks.ClientHasTweak(victim.connectionId, CLIENT_TWEAK))
            {
                victim.isReady = false;
                window.uninformedVictim = victim;
            }
            return window;
        }

        internal static void CloseDamageWindow(PlayerShip ship, DamageWindow window)
        {
            if (!window.isOpen)
                return;
            NetworkMatch.m_postgame = true;
            if (window.uninformedVictim == null)
                return;
            window.uninformedVictim.isReady = true;
            hitpointsLastSent.SetValue(ship.c_player, (float)ship.c_player.m_hitpoints);
        }

        internal static bool KeepMatchOverScreen(int slot, ref UIElementType type)
        {
            if (type != UIElementType.MP_DEATH_OVERLAY || !IsRunning)
                return true;
            UIElement current = UIManager.m_overlay_element[slot];
            if (current.m_alive && !current.m_fade_die && current.m_type == UIElementType.MP_POSTGAME_OVERLAY)
                return false;
            type = UIElementType.MP_POSTGAME_OVERLAY;
            return true;
        }
    }
}
