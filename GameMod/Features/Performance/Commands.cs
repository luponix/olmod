namespace GameMod.Perf
{
    static class Commands
    {
        public static void Register()
        {
            uConsole.RegisterCommand("audio_budget", "Set how many copies of one 3D sound clip can play at once beyond the exempt distance (0 = no cap): audio_budget [n] [exempt metres]", AudioBudget.CmdAudioBudget);
            uConsole.RegisterCommand("framepacing", "Frame limiter and frame interval recorder: framepacing [precise|engine|margin <ms>|stats|reset|dump [file]]", FramePacer.CmdFramePacing);
            uConsole.RegisterCommand("perf_gc_defer", "1 = no automatic garbage collection while the local ship is alive in a match, it runs at death instead, 0 = engine default: perf_gc_defer [0|1] [budget MB]", GcDeferral.CmdGcDefer);
        }
    }
}
