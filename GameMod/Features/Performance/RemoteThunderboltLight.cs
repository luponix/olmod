using Overload;
using UnityEngine;

namespace GameMod.Perf
{
    static class RemoteThunderboltLight
    {
        const int ThunderboltLight = 4;
        const float DarkIntensity = 0.01f;

        public static void SwitchOffWhenDark(PlayerShip ship)
        {
            if (!ship.m_light_tb_enabled || ship.c_player == null || ship.c_player.isLocalPlayer || ship.c_lights == null || ship.c_lights.Length <= ThunderboltLight)
                return;
            Light light = ship.c_lights[ThunderboltLight];
            if (light == null || light.intensity >= DarkIntensity)
                return;
            ship.m_light_tb_enabled = false;
            light.enabled = false;
        }
    }
}
