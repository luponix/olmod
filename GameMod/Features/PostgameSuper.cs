using Overload;

namespace GameMod
{
    internal static class PostgameSuper
    {
        internal static void TickSuperTimer(ref float ___m_spawn_super_timer)
        {
            if (!Overload.NetworkManager.IsServer() || MPInstareap.IsActiveServer ||
                NetworkMatch.GetMatchState() != MatchState.POSTGAME || !(___m_spawn_super_timer > 0f))
                return;
            ___m_spawn_super_timer -= RUtility.FRAMETIME_GAME;
            if (___m_spawn_super_timer <= 0f)
            {
                if (NetworkMatch.SpawnSuperPowerup())
                    GameManager.m_local_player.CallRpcShowWarningMessage(1);
                NetworkMatch.SetSpawnSuperTimer();
            }
        }
    }
}
