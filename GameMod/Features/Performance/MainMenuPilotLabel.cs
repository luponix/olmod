using Overload;

namespace GameMod.Perf
{
    static class MainMenuPilotLabel
    {
        static string label;
        static string labelPilot;
        static Loc.Lang labelLanguage;

        public static string Text()
        {
            string pilot = PilotManager.PilotName;
            if (label == null || pilot != labelPilot || labelLanguage != MenuManager.opt_language)
            {
                labelPilot = pilot;
                labelLanguage = MenuManager.opt_language;
                label = Loc.LS("PILOT:") + " " + pilot.ToUpper();
            }
            return label;
        }
    }
}
