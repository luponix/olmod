using Overload;
using UnityEngine;

namespace GameMod
{
    static class ServerCpuLoadHud
    {
        const float WARNING_START_PERCENT = 60f;
        const float WARNING_FULL_PERCENT = 100f;

        public static void Draw(UIElement uie)
        {
            if (ServerCpuLoad.Show == ServerCpuLoad.ShowMode.OFF || !GameplayManager.ShowHud || !GameplayManager.IsMultiplayerActive || !ServerCpuLoad.HasRecentValue || Replay.Hud.Suppressed) {
                return;
            }
            if (ServerCpuLoad.Show == ServerCpuLoad.ShowMode.HIGH_LOAD && ServerCpuLoad.Percent < ServerCpuLoad.HIGH_LOAD_PERCENT) {
                return;
            }
            float warning = Mathf.InverseLerp(WARNING_START_PERCENT, WARNING_FULL_PERCENT, ServerCpuLoad.Percent);
            Color valueColor = Color.Lerp(UIManager.m_col_good_ping, UIManager.m_col_em5, warning);
            Vector2 belowRightWeaponPanel = new Vector2(448f + 35f, UIManager.UI_TOP - 128f + 105f);
            uie.DrawStringSmall(Loc.LS("SERVER LOAD:"), belowRightWeaponPanel + Vector2.right * 16f, 0.4f, StringOffset.RIGHT, UIManager.m_col_good_ping, uie.m_alpha * 0.5f, -1f);
            uie.DrawStringSmall(ServerCpuLoad.Percent + "%", belowRightWeaponPanel + Vector2.right * 24f, 0.4f, StringOffset.LEFT, valueColor, uie.m_alpha, -1f);
        }
    }
}
