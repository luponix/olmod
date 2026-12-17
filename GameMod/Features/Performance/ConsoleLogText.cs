namespace GameMod.Perf
{
    static class ConsoleLogText
    {
        static bool stale;

        public static bool CanRefresh()
        {
            if (uConsole.IsOn())
                return true;
            stale = true;
            return false;
        }

        public static void RefreshWhenOpened(uConsoleGUI gui)
        {
            if (!stale || !uConsole.IsOn())
                return;
            stale = false;
            gui.RefreshLogText();
        }
    }
}
