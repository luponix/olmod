using Overload;
using UnityEngine.Networking;

namespace GameMod
{
    internal static class EarlyRespawn
    {
        const float RESERVE_SECONDS = 0.05f;

        internal static void SendReadyEarly(PlayerShip ship)
        {
            if (!ship.isLocalPlayer || Overload.NetworkManager.IsServer() || !UIElement.ReadyToRespawn || ship.m_ready_to_respawn)
                return;

            if (ship.m_dead_timer <= ship.c_player.m_avg_ping_ms / 1000f + RESERVE_SECONDS)
            {
                ship.m_ready_to_respawn = true;
                ship.CallCmdReadyToRespawn();
            }
        }

        internal static void CloseDeathMenu(NetworkMessage msg)
        {
            if (!PlayerShip.DeathPaused || Overload.NetworkManager.IsServer())
                return;

            msg.reader.SeekZero();
            NetworkInstanceId respawned = msg.reader.ReadNetworkId();
            msg.reader.SeekZero();
            if (respawned != GameManager.m_local_player.netId)
                return;

            if (GameplayManager.m_gameplay_state == GameplayState.MENUS)
            {
                MenuManager.ResumeFromPauseMenu();
                MenuManager.SwitchToGame();
            }
            MenuManager.RecoverFromDeathMenu(false);
        }
    }
}
