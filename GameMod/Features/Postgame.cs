using Overload;

namespace GameMod
{
    internal static class Postgame
    {
        internal static bool IsRunning
        {
            get { return NetworkMatch.GetMatchState() == MatchState.POSTGAME; }
        }

        internal static bool UnlockDamage()
        {
            if (!Overload.NetworkManager.IsServer() || !NetworkMatch.m_postgame || !IsRunning)
                return false;
            NetworkMatch.m_postgame = false;
            return true;
        }

        internal static void LockDamage(bool wasUnlocked)
        {
            if (wasUnlocked)
                NetworkMatch.m_postgame = true;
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
