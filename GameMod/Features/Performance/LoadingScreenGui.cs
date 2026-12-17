using Overload;

namespace GameMod.Perf
{
    static class LoadingScreenGui
    {
        public static void Apply(GameManager gm)
        {
            bool needLayout = gm.m_show_loading_screen || GameManager.m_fatal_error_message != null;
            if (gm.useGUILayout != needLayout)
                gm.useGUILayout = needLayout;
        }
    }
}
