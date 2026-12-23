using Overload;
using UnityEngine;

namespace GameMod.Overrides
{
    static partial class PlayerShipOverride
    {
        public static void UpdateOnServer(PlayerShip ps)
        {
            if (!GameManager.m_initialized || GameplayManager.GamePaused)
            {
                return;
            }
            ps.c_player.DoFrame();
            setRefireChargeTime(ps, getRefireChargeTime(ps) - RUtility.FRAMETIME_GAME * ((!ps.c_player.m_overdrive) ? 1f : 2f));
            setRefireChargeTime(ps, Mathf.Clamp(getRefireChargeTime(ps), 0f, float.PositiveInfinity));
            ps.m_refire_time -= RUtility.FRAMETIME_GAME * ((!ps.c_player.m_overdrive) ? 1f : 1.5f);
            ps.m_refire_time = Mathf.Clamp(ps.m_refire_time, 0f, float.PositiveInfinity);
            ps.m_refire_missile_time -= RUtility.FRAMETIME_GAME;
            ps.m_refire_missile_time = Mathf.Clamp(ps.m_refire_missile_time, 0f, float.PositiveInfinity);
            ps.m_refire_flare_time -= RUtility.FRAMETIME_GAME;
            if (Server.IsActive() && ps.c_player.m_unlock_headlight && ps.m_headlights_on && !ps.c_player.m_unlock_accessory_free)
            {
                ps.c_player.UseEnergy(0.3f * RUtility.FRAMETIME_GAME);
            }
            setLavaDmg(ps, Mathf.Min(1f, getLavaDmg(ps) + RUtility.FRAMETIME_GAME * 3f));
            ps.m_stun_amt = Mathf.Max(0f, ps.m_stun_amt - RUtility.FRAMETIME_GAME);
            if ((bool)ps.m_dead)
            {
                if (NetworkManager.IsMultiplayerSceneLoaded())
                {
                    NetworkSpawnPlayer.DeadUpdate(ps);
                }
                else
                {
                    deadUpdate(ps);
                }
                return;
            }
            if ((bool)ps.m_dying)
            {
                dyingUpdate(ps);
                return;
            }
            setRandomTimer(ps, getRandomTimer(ps) - RUtility.FRAMETIME_GAME);
            if (getRandomTimer(ps) < 0f)
            {
                int num2 = (int)(UnityEngine.Random.value * 1024f);
                if ((num2 & 1) != 0)
                {
                    ps.m_dying.RandomizeCryptoKey();
                }
                if ((num2 & 2) != 0)
                {
                    ps.m_dying_timer.RandomizeCryptoKey();
                }
                if ((num2 & 4) != 0)
                {
                    ps.m_dead.RandomizeCryptoKey();
                }
                setRandomTimer(ps, UnityEngine.Random.Range(0.2f, 0.9f));
            }
        }
    }
}
